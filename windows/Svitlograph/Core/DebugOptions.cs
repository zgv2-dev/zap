using System.Text.Json;

namespace Svitlograph.Core;

/// Test switches, read from LocalState\debug.json. Only Debug builds look at them; Release ignores the file.
public sealed class DebugOptions
{
    /// Pretend the network is down (no request leaves the app).
    public bool Offline { get; set; }
    /// Replace today's data: "off" (no power now), "maybe" (possible outage now, tomorrow unpublished),
    /// "soon" (an outage starts at the next half hour).
    public string? Scenario { get; set; }
    /// Overrides the notification lead time, in minutes.
    public int? LeadMinutes { get; set; }
    /// Multiplies every font size, to check layouts at large text.
    public double TextScale { get; set; } = 1;
    /// Steps to skip on a data change, for bisecting ("tray", "widgets", "notify").
    public string Skip { get; set; } = "";
    /// Pretend the PC's clock is off by this many seconds (to test the server-time correction).
    public double PcClockSkewSeconds { get; set; }

    public static DebugOptions Current { get; private set; } = new();

    public static void Reload()
    {
#if DEBUG
        try
        {
            var p = Store.PathOf("debug.json");
            Current = File.Exists(p)
                ? JsonSerializer.Deserialize<DebugOptions>(File.ReadAllText(p), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new()
                : new();
        }
        catch (Exception e) { Log.Write("debug.json: " + e.Message); Current = new(); }
#endif
    }

    public static void ThrowIfOffline()
    {
        if (Current.Offline) throw new HttpFailure("Офлайн (тест)");
    }

    /// Debug scenarios rewrite today's (and tomorrow's) slots for every queue.
    public static Schedule? Apply(Schedule? s, string queue, DateTimeOffset now)
    {
        if (Current.Scenario is not { } sc) return s;
        var today = Kyiv.Today(now);
        int slot = Kyiv.Slot(now);
        var t = Enumerable.Repeat(Power.On, 48).ToArray();
        var m = Enumerable.Repeat(Power.On, 48).ToArray();
        for (int i = 12; i < 18; i++) t[i] = Power.Off; // 06:00–09:00, earlier today
        bool tomorrow = true;
        switch (sc)
        {
            case "off":
                for (int i = Math.Max(0, slot - 2); i < Math.Min(48, slot + 4); i++) t[i] = Power.Off;
                if (slot + 4 < 48) t[slot + 4] = Power.Maybe;
                break;
            case "maybe":
                for (int i = Math.Max(0, slot - 6); i < slot; i++) t[i] = Power.Off;
                t[slot] = Power.Maybe;
                tomorrow = false;
                break;
            case "soon":
                for (int i = slot + 1; i < Math.Min(48, slot + 7); i++) t[i] = Power.Off;
                break;
            default:
                return s;
        }
        for (int i = 18; i < 24; i++) m[i] = Power.Off;
        for (int i = 37; i < 43; i++) m[i] = Power.Off;
        var days = new List<DaySchedule> { new(Kyiv.DayKey(today), t) };
        if (tomorrow) days.Add(new(Kyiv.DayKey(today.AddDays(1)), m));
        return new Schedule(queue, days, s?.FetchedAt ?? now);
    }
}
