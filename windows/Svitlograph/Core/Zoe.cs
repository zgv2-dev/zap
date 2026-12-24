using System.Text.RegularExpressions;

namespace Svitlograph.Core;

/// Schedules from the official posts on https://www.zoe.com.ua/outage/ (HTML). The posts list only OFF intervals
/// in 30-minute steps, per queue; everything else is ON. One page holds every queue, so it is parsed once for all.
public static class Zoe
{
    public const string Url = "https://www.zoe.com.ua/outage/";

    static readonly string[] Months = ["СІЧНЯ", "ЛЮТОГО", "БЕРЕЗНЯ", "КВІТНЯ", "ТРАВНЯ", "ЧЕРВНЯ",
        "ЛИПНЯ", "СЕРПНЯ", "ВЕРЕСНЯ", "ЖОВТНЯ", "ЛИСТОПАДА", "ГРУДНЯ"];

    static readonly Regex ArticleRe = new(@"<article[^>]*>.*?<h2[^>]*>(.*?)</h2>(.*?)</article>",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex TitleDateRe = new(@"(\d{1,2})\s+(" + string.Join("|", Months) + ")", RegexOptions.Compiled);
    static readonly Regex LineRe = new(@"^[ \t]*(\d\.\d)[ \t]*:[ \t]*(.*)$", RegexOptions.Multiline | RegexOptions.Compiled);
    static readonly Regex IntervalRe = new(@"(\d{1,2}:\d{2})\s*[–—-]\s*(\d{1,2}:\d{2})", RegexOptions.Compiled);
    static readonly Regex BrRe = new(@"<br\s*/?>|</p>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex TagRe = new(@"<[^>]+>", RegexOptions.Compiled);

    /// Today and tomorrow (Kyiv) for every queue: day key → queue → 48 slots.
    public static async Task<Dictionary<string, Dictionary<string, string>>> FetchAsync(DateTimeOffset now, CancellationToken ct = default)
    {
        var html = await Http.GetAsync(Url, ct);
        var result = Parse(html, now);
        if (result.Count == 0) throw new HttpFailure("Графік не знайдено на zoe.com.ua");
        return result;
    }

    public static Dictionary<string, Dictionary<string, string>> Parse(string html, DateTimeOffset now)
    {
        var today = Kyiv.Today(now);
        var dates = new[] { today, today.AddDays(1) };
        var result = new Dictionary<string, Dictionary<string, string>>();
        foreach (Match m in ArticleRe.Matches(html))
        {
            var title = StripTags(m.Groups[1].Value).ToUpperInvariant();
            var dm = TitleDateRe.Match(title);
            if (!dm.Success || !int.TryParse(dm.Groups[1].Value, out var dayNum)) continue;
            int monthIdx = Array.IndexOf(Months, dm.Groups[2].Value);
            var date = dates.Cast<DateTime?>().FirstOrDefault(d => d!.Value.Day == dayNum && d.Value.Month == monthIdx + 1);
            if (date is null) continue;
            var key = Kyiv.DayKey(date.Value);
            if (result.ContainsKey(key)) continue; // newest first: keep the latest update

            var text = DecodeEntities(StripTags(BrRe.Replace(m.Groups[2].Value, "\n")));
            var lines = new Dictionary<string, string>();
            foreach (Match l in LineRe.Matches(text)) lines[l.Groups[1].Value] = l.Groups[2].Value;
            if (lines.Count == 0) continue;

            var byQueue = new Dictionary<string, string>();
            foreach (var q in Schedule.AllQueues)
            {
                var off = lines.TryGetValue(q, out var line)
                    ? IntervalRe.Matches(line).Select(x => (x.Groups[1].Value, x.Groups[2].Value)).ToList()
                    : [];
                byQueue[q] = Slots.Format(ToSlots(off));
            }
            result[key] = byQueue;
        }
        return result;
    }

    static string StripTags(string s) => TagRe.Replace(s, "");

    static string DecodeEntities(string s) => s
        .Replace("&#8211;", "–").Replace("&#8212;", "—").Replace("&ndash;", "–").Replace("&mdash;", "—")
        .Replace("&nbsp;", " ").Replace("&amp;", "&").Replace("\u00A0", " ").Replace("\r", "");

    static Power[] ToSlots(List<(string, string)> off)
    {
        var slots = Enumerable.Repeat(Power.On, 48).ToArray();
        foreach (var (s, e) in off)
        {
            if (ToSlot(s) is not { } from || ToSlot(e) is not { } to) continue;
            if (to <= from) to = 48; // "24:00", or start > end = until midnight
            for (int i = from; i < Math.Min(to, 48); i++) slots[i] = Power.Off;
        }
        return slots;
    }

    static int? ToSlot(string hhmm)
    {
        var p = hhmm.Trim().Split(':');
        if (p.Length != 2 || !int.TryParse(p[0], out var h) || !int.TryParse(p[1], out var m)) return null;
        return Math.Clamp(h * 2 + m / 30, 0, 48);
    }
}
