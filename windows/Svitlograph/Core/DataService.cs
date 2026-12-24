namespace Svitlograph.Core;

/// Settings, the cached schedule and the address table, shared by the tray app and the widget provider.
public sealed class DataService
{
    public static readonly DataService Instance = new();

    public Settings Settings { get; private set; }
    public ScheduleCache Cache { get; private set; }
    /// The last refresh failed: show the cache with its time.
    public bool Offline { get; private set; }
    public bool Refreshing { get; private set; }
    public string? LastError { get; private set; }

    /// Something the UI shows changed (data, settings, offline state).
    public event Action? Changed;

    DateTime _settingsStamp, _cacheStamp;
    readonly SemaphoreSlim _refreshGate = new(1, 1);
    List<AddressRow>? _rows;
    Task<List<AddressRow>>? _rowsTask;

    DataService()
    {
        DebugOptions.Reload();
        Settings = Store.Load<Settings>(Store.SettingsFile);
        Cache = Store.Load<ScheduleCache>(Store.ScheduleFile);
        _settingsStamp = Store.Stamp(Store.SettingsFile);
        _cacheStamp = Store.Stamp(Store.ScheduleFile);
    }

    /// The current instant: the PC's UTC clock, corrected from server time when it is off (see Clock).
    /// Every Kyiv time is derived from it, never from the PC's time zone.
    public static DateTimeOffset Now => Clock.Now;

    public Schedule? ScheduleFor(SavedAddress? a)
    {
        if (a is null) return null;
        return DebugOptions.Apply(Cache.For(a.Queue), a.Queue, Now);
    }

    public bool HasData => Cache.Days.Count > 0;

    /// Re-read files another process may have written (the widget process and the tray app share them).
    public bool ReloadIfChanged()
    {
        bool changed = false;
        var s = Store.Stamp(Store.SettingsFile);
        if (s != _settingsStamp) { _settingsStamp = s; Settings = Store.Load<Settings>(Store.SettingsFile); changed = true; }
        var c = Store.Stamp(Store.ScheduleFile);
        if (c != _cacheStamp) { _cacheStamp = c; Cache = Store.Load<ScheduleCache>(Store.ScheduleFile); changed = true; }
        if (changed) Changed?.Invoke();
        return changed;
    }

    public void SaveSettings()
    {
        Store.Save(Store.SettingsFile, Settings);
        _settingsStamp = Store.Stamp(Store.SettingsFile);
        Changed?.Invoke();
    }

    public void ReloadDebug()
    {
        DebugOptions.Reload();
        Changed?.Invoke();
    }

    public async Task RefreshAsync()
    {
        if (!await _refreshGate.WaitAsync(0)) return; // one at a time
        Refreshing = true;
        try
        {
            DebugOptions.Reload();
            var days = await Zoe.FetchAsync(Now);
            Cache = new ScheduleCache { FetchedAt = Now, Days = days };
            Store.Save(Store.ScheduleFile, Cache);
            _cacheStamp = Store.Stamp(Store.ScheduleFile);
            Offline = false;
            LastError = null;
            Log.Write($"refresh ok: {string.Join(", ", days.Keys)}");
        }
        catch (Exception e)
        {
            Offline = true;
            LastError = e.Message;
            Log.Write("refresh failed: " + e.Message);
        }
        finally
        {
            Refreshing = false;
            _refreshGate.Release();
            Changed?.Invoke();
        }
    }

    /// The address table, downloaded once a day and kept in LocalState.
    public Task<List<AddressRow>> AddressRowsAsync()
    {
        if (_rows != null) return Task.FromResult(_rows);
        if (_rowsTask is { IsFaulted: false }) return _rowsTask;
        return _rowsTask = Task.Run(async () =>
        {
            var cached = Store.Load<AddressTableCache>(Store.AddressesFile);
            if (cached.Json.Length > 2 && Now - cached.FetchedAt < TimeSpan.FromDays(1))
                return _rows = AddressBook.Parse(cached.Json);
            try
            {
                var json = await AddressBook.DownloadAsync();
                Store.Save(Store.AddressesFile, new AddressTableCache { FetchedAt = Now, Json = json });
                return _rows = AddressBook.Parse(json);
            }
            catch when (cached.Json.Length > 2)
            {
                return _rows = AddressBook.Parse(cached.Json);
            }
        });
    }

    // ---- addresses ----

    public SavedAddress? Selected => Settings.Selected;

    public void Select(string id)
    {
        Settings.SelectedId = id;
        SaveSettings();
    }

    public SavedAddress Add(string name, string street, string house, string queue)
    {
        var a = new SavedAddress { Name = name.Trim(), Street = street, House = house.Trim(), Queue = queue };
        Settings.Addresses.Add(a);
        Settings.SelectedId ??= a.Id;
        if (Settings.Addresses.Count == 1) Settings.SelectedId = a.Id;
        SaveSettings();
        return a;
    }

    public void Rename(string id, string name)
    {
        var a = Settings.Addresses.FirstOrDefault(x => x.Id == id);
        if (a is null) return;
        a.Name = name.Trim();
        SaveSettings();
    }

    /// Removes an address; returns what Undo needs.
    public (SavedAddress Address, int Index, bool WasSelected)? Delete(string id)
    {
        int i = Settings.Addresses.FindIndex(x => x.Id == id);
        if (i < 0) return null;
        var a = Settings.Addresses[i];
        bool sel = Settings.Selected?.Id == id;
        Settings.Addresses.RemoveAt(i);
        if (sel) Settings.SelectedId = Settings.Addresses.FirstOrDefault()?.Id;
        SaveSettings();
        return (a, i, sel);
    }

    public void Undo((SavedAddress Address, int Index, bool WasSelected) d)
    {
        Settings.Addresses.Insert(Math.Min(d.Index, Settings.Addresses.Count), d.Address);
        if (d.WasSelected) Settings.SelectedId = d.Address.Id;
        SaveSettings();
    }

    public static readonly string[] NameSuggestions = ["Дім", "Робота", "Батьки", "Дача"];

    public IEnumerable<string> FreeNames(string? exceptId = null) =>
        NameSuggestions.Where(n => !Settings.Addresses.Any(a => a.Id != exceptId && a.Name == n));

    public int LeadMinutes => DebugOptions.Current.LeadMinutes ?? Settings.LeadMinutes;
}
