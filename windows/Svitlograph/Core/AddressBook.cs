using System.Text;
using System.Text.Json;

namespace Svitlograph.Core;

public sealed record AddressRow(string Street, string House, string Queue, string NotOff, string NormStreet);

/// Address → черга via zoe.com.ua's "Дізнатися свою чергу" Apps Script. One call returns the whole table
/// (~13k rows): [street, house, queue, hours-not-switched-off, emergency-queue].
public static class AddressBook
{
    const string Script = "https://script.google.com/macros/s/AKfycbwFgBo9W8JL_7FqghJ1hDiE-Fyxzs4GZJAq2xhTseOiv5ZnkusMKj0_g9R0DJKko19r/callback?nocache_id=1";

    /// Replicates google.script.run.getData(); the response is `)]}'` + [["op.exec",[0,"(json string)"]],...].
    public static async Task<string> DownloadAsync(CancellationToken ct = default)
    {
        var body = await Http.PostFormAsync(Script,
            new Dictionary<string, string> { ["request"] = "[\"getData\",\"[]\",null,[0],null,null,1,0]" },
            new Dictionary<string, string> { ["X-Same-Domain"] = "1" }, ct);
        int start = body.IndexOf('[');
        if (start < 0) throw new HttpFailure("Не вдалося прочитати список адрес");
        using var outer = JsonDocument.Parse(body[start..]);
        var tableJson = outer.RootElement[0][1][1].GetString() ?? throw new HttpFailure("Не вдалося прочитати список адрес");
        Parse(tableJson); // validate before it is cached
        return tableJson;
    }

    public static List<AddressRow> Parse(string tableJson)
    {
        using var doc = JsonDocument.Parse(tableJson);
        var rows = new List<AddressRow>();
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Array) continue;
            string Col(int i)
            {
                if (i >= item.GetArrayLength()) return "";
                var c = item[i];
                return c.ValueKind switch
                {
                    JsonValueKind.String => c.GetString() ?? "",
                    JsonValueKind.Number => c.GetRawText(),
                    _ => "",
                };
            }
            var street = Col(0);
            rows.Add(new AddressRow(street, Col(1), Col(2).Trim(), Col(3), Norm(street)));
        }
        return rows;
    }

    static readonly HashSet<string> Prefixes =
        ["вул", "вулиця", "пр", "просп", "проспект", "бул", "бульвар", "пров", "провулок", "пл", "площа", "ш", "шосе"];

    public static string Norm(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s.ToLowerInvariant())
        {
            switch (ch)
            {
                case 'ʼ' or '’' or '\'' or '`' or '"': continue;
                case '–' or '—': sb.Append('-'); break;
                case '.': sb.Append(' '); break;
                default: sb.Append(ch); break;
            }
        }
        return sb.ToString();
    }

    static List<string> StreetWords(string query) => Norm(query)
        .Split([',', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries)
        .Where(w => w.Length > 1 && !Prefixes.Contains(w)).ToList();

    /// Distinct street names that contain every typed word, best (prefix) matches first.
    public static List<string> Streets(IReadOnlyList<AddressRow> rows, string query, int max = 8)
    {
        var words = StreetWords(query);
        if (words.Count == 0) return [];
        var seen = new HashSet<string>();
        var hits = new List<(string Street, int Rank)>();
        foreach (var r in rows)
        {
            if (!words.All(w => r.NormStreet.Contains(w))) continue;
            if (!seen.Add(r.Street)) continue;
            // Rank: a word of the name starts with the first typed word.
            bool prefix = r.NormStreet.Split([' ', '-', ','], StringSplitOptions.RemoveEmptyEntries)
                .Any(p => p.StartsWith(words[0], StringComparison.Ordinal));
            hits.Add((r.Street, prefix ? 0 : 1));
        }
        return hits.OrderBy(h => h.Rank).ThenBy(h => h.Street.Length).ThenBy(h => h.Street, StringComparer.Create(new System.Globalization.CultureInfo("uk-UA"), false))
            .Take(max).Select(h => h.Street).ToList();
    }

    /// House numbers listed for a street; ranges like "7-13" stay as they are.
    public static List<string> Houses(IReadOnlyList<AddressRow> rows, string street)
    {
        var o = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rows)
        {
            if (r.Street != street) continue;
            foreach (var part in r.House.Split(['|', ',', ';'], StringSplitOptions.RemoveEmptyEntries))
            {
                var head = part.Trim().Split([' ', '/'], 2)[0];
                if (head.Length > 0 && seen.Add(head)) o.Add(head);
            }
        }
        return o.OrderBy(h => LeadingNumber(h)).ThenBy(h => h, StringComparer.Ordinal).ToList();
    }

    static int LeadingNumber(string h)
    {
        var d = new string(h.TakeWhile(char.IsAsciiDigit).ToArray());
        return int.TryParse(d, out var n) ? n : int.MaxValue;
    }

    /// Queue for a street + house: null = not found; "" = never switched off by the hourly schedule.
    public static AddressRow? Find(IReadOnlyList<AddressRow> rows, string street, string house)
    {
        var h = house.Trim();
        if (h.Length == 0) return null;
        // A house can be listed twice (e.g. one entrance without a queue): prefer the row that has one.
        var hits = rows.Where(r => r.Street == street && HouseMatches(r.House, h)).ToList();
        return hits.FirstOrDefault(r => r.Queue.Length > 0) ?? hits.FirstOrDefault();
    }

    /// House fields look like "1|3|6Б", "7-13", "10 п.1–2", "24/Соборний 68".
    public static bool HouseMatches(string field, string house)
    {
        var h = house.ToLowerInvariant();
        var digits = new string(h.TakeWhile(char.IsAsciiDigit).ToArray());
        bool allDigits = h.Length > 0 && digits.Length == h.Length;
        foreach (var part in Norm(field).Split(['|', ',', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            var p = part.Trim();
            var head = new string(p.TakeWhile(c => c != ' ' && c != '/').ToArray());
            if (head == h) return true;
            if (allDigits && int.TryParse(digits, out var n))
            {
                var ends = head.Split('-');
                if (ends.Length == 2 && int.TryParse(ends[0], out var a) && int.TryParse(ends[1], out var b) && a <= b && n >= a && n <= b)
                    return true;
            }
        }
        return false;
    }

    /// "Соборний проспект" → "Соборний"-style short street for labels: drops the type word.
    public static string ShortStreet(string street)
    {
        var words = street.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => !Prefixes.Contains(Norm(w).Trim())).ToArray();
        return words.Length > 0 ? string.Join(' ', words) : street;
    }
}
