namespace Svitlograph.Core;

/// The current state, when it started and when it changes next.
public sealed record NowStatus(Power? Power, DateTimeOffset? Since, DateTimeOffset? ChangesAt, Power? Next)
{
    public static readonly NowStatus None = new(null, null, null, null);

    public string Label => Power switch
    {
        Core.Power.On => "Світло є",
        Core.Power.Off => "Світла немає",
        Core.Power.Maybe => "Може не бути",
        _ => "Немає графіка",
    };

    /// Hero subline: "до 17:00 · ще 4 год 14 хв", "увімкнуть о 20:30 · ще 2 год 14 хв".
    public string Sub(DateTimeOffset now) => Join(Until(now), Countdown(now), " · ");

    /// Tooltip second half, the same facts as the hero.
    public string TooltipTail(DateTimeOffset now) => Power == Core.Power.Off
        ? Join(Until(now), Countdown(now), ", ")
        : Countdown(now) ?? "";

    /// "до 17:00" (on / maybe) or "увімкнуть о 20:30" (off); null-safe texts when nothing changes.
    public string? Until(DateTimeOffset now)
    {
        if (ChangesAt is not { } at)
        {
            return Power switch
            {
                Core.Power.On => "відключень не заплановано",
                Core.Power.Off => "до кінця графіка",
                Core.Power.Maybe => "до кінця графіка",
                _ => null,
            };
        }
        if (Power == Core.Power.Off)
            return "увімкнуть " + When(at, now);
        bool tomorrow = Kyiv.DayKey(at) != Kyiv.DayKey(now);
        var hhmm = Kyiv.Hhmm(at);
        if (tomorrow && hhmm == "00:00") return "до півночі";
        return "до " + (tomorrow ? "завтра " : "") + hhmm;
    }

    static string When(DateTimeOffset at, DateTimeOffset now)
    {
        var t = Kyiv.Hhmm(at);
        if (Kyiv.DayKey(at) == Kyiv.DayKey(now)) return "о " + t;
        return t == "00:00" ? "опівночі" : "завтра о " + t;
    }

    /// "ще 4 год 14 хв" from the start of the current minute; null without a known change.
    public string? Countdown(DateTimeOffset now) => ChangesAt is { } at ? Texts.Left(at, now) : null;

    static string Join(string? a, string? b, string sep) =>
        string.Join(sep, new[] { a, b }.Where(s => !string.IsNullOrEmpty(s)));
}

public static class StatusExt
{
    public static NowStatus Status(this Schedule s, DateTimeOffset now)
    {
        var today = s.TodayOf(now);
        if (today is null || today.Slots.Length != 48) return NowStatus.None;
        var day = Kyiv.Today(now);
        int slot = Kyiv.Slot(now);
        var power = today.Slots[slot];
        int first = slot;
        while (first > 0 && today.Slots[first - 1] == power) first--;
        var since = Kyiv.SlotStart(day, first);
        var rest = today.Slots.Skip(slot + 1).Concat(s.TomorrowOf(now)?.Slots ?? []).ToList();
        int idx = rest.FindIndex(p => p != power);
        if (idx < 0) return new NowStatus(power, since, null, null);
        return new NowStatus(power, since, Kyiv.SlotStart(day, slot + 1 + idx), rest[idx]);
    }

    /// Every future start of an outage (off or maybe) that follows power, today + tomorrow.
    public static List<(DateTimeOffset Start, Interval Run, Power Kind)> UpcomingOutages(this Schedule s, DateTimeOffset after)
    {
        var o = new List<(DateTimeOffset, Interval, Power)>();
        var days = s.Days.OrderBy(d => d.Date).ToList();
        for (int i = 0; i < days.Count; i++)
        {
            if (Kyiv.FromKey(days[i].Date) is not { } date) continue;
            var prevLast = i > 0 ? days[i - 1].Slots[47] : Power.On;
            var runs = days[i].Intervals();
            for (int r = 0; r < runs.Count; r++)
            {
                var run = runs[r];
                if (run.Power == Power.On) continue;
                // Only where power was on right before: an off run right after a "maybe" run is the same event.
                var before = r > 0 ? runs[r - 1].Power : prevLast;
                if (before != Power.On) continue;
                var start = Kyiv.SlotStart(date, run.FromSlot);
                if (start > after) o.Add((start, run, run.Power));
            }
        }
        return o;
    }
}
