namespace Svitlograph.Core;

/// Power state for one half-hour slot.
public enum Power { On, Off, Maybe }

/// All schedule maths happens on the Kyiv wall clock, whatever the PC's time zone is.
public static class Kyiv
{
    public static readonly TimeZoneInfo Zone = Find();

    static TimeZoneInfo Find()
    {
        foreach (var id in new[] { "Europe/Kyiv", "Europe/Kiev", "FLE Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("Kyiv", TimeSpan.FromHours(2), "Kyiv", "Kyiv");
    }

    /// Kyiv wall-clock time of an instant.
    public static DateTime Local(DateTimeOffset t) => TimeZoneInfo.ConvertTime(t, Zone).DateTime;

    public static string DayKey(DateTimeOffset t) => Local(t).ToString("yyyy-MM-dd");

    public static string DayKey(DateTime kyivDate) => kyivDate.ToString("yyyy-MM-dd");

    /// Instant of a Kyiv wall-clock time.
    public static DateTimeOffset At(DateTime kyivLocal)
    {
        var unspecified = DateTime.SpecifyKind(kyivLocal, DateTimeKind.Unspecified);
        // Skipped hour in spring: move forward; ambiguous hour in autumn: take the first one.
        if (Zone.IsInvalidTime(unspecified)) unspecified = unspecified.AddHours(1);
        var offset = Zone.IsAmbiguousTime(unspecified)
            ? Zone.GetAmbiguousTimeOffsets(unspecified).Max()
            : Zone.GetUtcOffset(unspecified);
        return new DateTimeOffset(unspecified, offset);
    }

    /// Kyiv midnight (as a Kyiv wall-clock date) of the day containing `t`.
    public static DateTime Today(DateTimeOffset t) => Local(t).Date;

    /// Start of half-hour `slot` counted from Kyiv day `day`; slots past 47 roll into the next days.
    public static DateTimeOffset SlotStart(DateTime day, int slot) => At(day.Date.AddDays(slot / 48).AddMinutes(slot % 48 * 30));

    public static int Slot(DateTimeOffset t)
    {
        var l = Local(t);
        return Math.Clamp(l.Hour * 2 + l.Minute / 30, 0, 47);
    }

    public static int MinuteOfDay(DateTimeOffset t)
    {
        var l = Local(t);
        return l.Hour * 60 + l.Minute;
    }

    public static string Hhmm(DateTimeOffset t) => Local(t).ToString("HH:mm");

    public static DateTime? FromKey(string key) =>
        DateTime.TryParseExact(key, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var d) ? d : null;
}

public static class Slots
{
    public static string Time(int slot) => slot >= 48 ? "24:00" : $"{slot / 2:00}:{slot % 2 * 30:00}";

    /// "nnnffm…" (48 chars) ↔ slots.
    public static Power[] Parse(string s)
    {
        var p = new Power[48];
        for (int i = 0; i < 48; i++)
            p[i] = i < s.Length ? s[i] switch { 'f' => Power.Off, 'm' => Power.Maybe, _ => Power.On } : Power.On;
        return p;
    }

    public static string Format(Power[] p) =>
        new(p.Select(x => x switch { Power.Off => 'f', Power.Maybe => 'm', _ => 'n' }).ToArray());
}

/// A run of equal power state, e.g. Off 08:00–12:00.
public sealed record Interval(Power Power, int FromSlot, int ToSlot)
{
    public string From => Slots.Time(FromSlot);
    public string To => Slots.Time(ToSlot);
    public string Range => $"{From}–{To}";
}

/// 48 half-hour slots, index 0 = 00:00–00:30 Kyiv time.
public sealed record DaySchedule(string Date, Power[] Slots)
{
    public List<Interval> Intervals()
    {
        var o = new List<Interval>();
        if (Slots.Length == 0) return o;
        int start = 0;
        for (int i = 1; i <= Slots.Length; i++)
        {
            if (i == Slots.Length || Slots[i] != Slots[start])
            {
                o.Add(new Interval(Slots[start], start, i));
                start = i;
            }
        }
        return o;
    }

    public List<Interval> OffIntervals() => Intervals().Where(i => i.Power != Power.On).ToList();
}

public sealed record Schedule(string Queue, List<DaySchedule> Days, DateTimeOffset FetchedAt)
{
    public DaySchedule? Day(string key) => Days.FirstOrDefault(d => d.Date == key);
    public DaySchedule? TodayOf(DateTimeOffset now) => Day(Kyiv.DayKey(now));
    public DaySchedule? TomorrowOf(DateTimeOffset now) => Day(Kyiv.DayKey(Kyiv.Today(now).AddDays(1)));

    public static readonly string[] AllQueues =
        Enumerable.Range(1, 6).SelectMany(i => new[] { $"{i}.1", $"{i}.2" }).ToArray();
}
