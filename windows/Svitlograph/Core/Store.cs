using System.Text.Json;
using System.Text.Json.Serialization;

namespace Svitlograph.Core;

public sealed class SavedAddress
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Street { get; set; } = "";
    public string House { get; set; } = "";
    public string Queue { get; set; } = "";

    /// "Соборна, 120", or "" when picked by queue only.
    [JsonIgnore] public string Place => Street.Length == 0 ? "" : House.Length == 0
        ? AddressBook.ShortStreet(Street) : $"{AddressBook.ShortStreet(Street)}, {House}";

    /// What lists and titles show: the name, else the street + house, else "Черга 3.1".
    [JsonIgnore] public string Title => Name.Length > 0 ? Name : Place.Length > 0 ? Place : $"Черга {Queue}";

    /// "Соборна, 120 · черга 3.1" (just "черга 3.1" for queue-only, and the title already says it then).
    [JsonIgnore] public string Detail => Place.Length > 0 && Name.Length > 0 ? $"{Place} · черга {Queue}"
        : Place.Length > 0 ? $"черга {Queue}" : Name.Length > 0 ? $"черга {Queue}" : "за чергою";
}

public sealed class Settings
{
    public List<SavedAddress> Addresses { get; set; } = [];
    public string? SelectedId { get; set; }
    public bool Notify { get; set; } = true;
    public int LeadMinutes { get; set; } = 15;
    public string Theme { get; set; } = "system";

    [JsonIgnore] public SavedAddress? Selected =>
        Addresses.FirstOrDefault(a => a.Id == SelectedId) ?? Addresses.FirstOrDefault();
}

public sealed class ScheduleCache
{
    public DateTimeOffset FetchedAt { get; set; }
    /// day key → queue → 48 slot chars.
    public Dictionary<string, Dictionary<string, string>> Days { get; set; } = [];

    public Schedule? For(string queue)
    {
        var days = Days.Where(d => d.Value.ContainsKey(queue))
            .Select(d => new DaySchedule(d.Key, Slots.Parse(d.Value[queue]))).OrderBy(d => d.Date).ToList();
        return days.Count == 0 ? null : new Schedule(queue, days, FetchedAt);
    }
}

public sealed class AddressTableCache
{
    public DateTimeOffset FetchedAt { get; set; }
    public string Json { get; set; } = "[]";
}

/// JSON files in the package's LocalState. Writes are atomic so the tray app and a widget-only process can share them.
public static class Store
{
    public static readonly string Folder = FindFolder();

    static string FindFolder()
    {
        try { return Windows.Storage.ApplicationData.Current.LocalFolder.Path; }
        catch
        {
            var p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Svitlograph");
            Directory.CreateDirectory(p);
            return p;
        }
    }

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    static readonly object Gate = new();

    public static string PathOf(string name) => System.IO.Path.Combine(Folder, name);

    public static T Load<T>(string name) where T : new()
    {
        lock (Gate)
        {
            try
            {
                var p = PathOf(name);
                if (File.Exists(p)) return JsonSerializer.Deserialize<T>(File.ReadAllText(p), Json) ?? new T();
            }
            catch (Exception e) { Log.Write($"load {name}: {e.Message}"); }
            return new T();
        }
    }

    public static void Save<T>(string name, T value)
    {
        lock (Gate)
        {
            try
            {
                var p = PathOf(name);
                var tmp = p + "." + Environment.ProcessId + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(value, Json));
                File.Move(tmp, p, true);
            }
            catch (Exception e) { Log.Write($"save {name}: {e.Message}"); }
        }
    }

    public static DateTime Stamp(string name)
    {
        try { return File.GetLastWriteTimeUtc(PathOf(name)); } catch { return default; }
    }

    public const string SettingsFile = "settings.json";
    public const string ScheduleFile = "schedule.json";
    public const string AddressesFile = "addresses.json";
}

public static class Log
{
    static readonly object Gate = new();

    public static void Write(string msg)
    {
        try
        {
            lock (Gate)
            {
                var p = Store.PathOf("log.txt");
                var fi = new FileInfo(p);
                if (fi.Exists && fi.Length > 512 * 1024) File.Move(p, p + ".old", true);
                File.AppendAllText(p, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{Environment.ProcessId}] {msg}\n");
            }
        }
        catch { }
    }
}
