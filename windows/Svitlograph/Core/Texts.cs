namespace Svitlograph.Core;

public static class Texts
{
    static readonly string[] MonthsGen = ["січня", "лютого", "березня", "квітня", "травня", "червня",
        "липня", "серпня", "вересня", "жовтня", "листопада", "грудня"];
    static readonly string[] DaysShort = ["нд", "пн", "вт", "ср", "чт", "пт", "сб"];

    /// "ще 4 год 14 хв", "ще 14 хв", "ще 2 год". Counted from the start of the current minute; no seconds.
    public static string Left(DateTimeOffset at, DateTimeOffset now)
    {
        var start = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, now.Offset);
        int mins = Math.Max(0, (int)Math.Floor((at - start).TotalMinutes));
        if (mins < 1) return "менше хвилини";
        int h = mins / 60, m = mins % 60;
        if (h == 0) return $"ще {m} хв";
        if (m == 0) return $"ще {h} год";
        return $"ще {h} год {m} хв";
    }

    /// "чт, 24 грудня"
    public static string DayTitle(DateTime kyivDate) =>
        $"{DaysShort[(int)kyivDate.DayOfWeek]}, {kyivDate.Day} {MonthsGen[kyivDate.Month - 1]}";

    /// "09:15", or "23 грудня, 09:15" when not today.
    public static string DataTime(DateTimeOffset at, DateTimeOffset now)
    {
        var l = Kyiv.Local(at);
        var t = l.ToString("HH:mm");
        return Kyiv.DayKey(at) == Kyiv.DayKey(now) ? t : $"{l.Day} {MonthsGen[l.Month - 1]}, {t}";
    }

    public const string Source = "Планові графіки АТ «Запоріжжяобленерго»";

    public static string LeadText(int minutes) => minutes switch
    {
        60 => "За 1 год",
        _ => $"За {minutes} хв",
    };
}
