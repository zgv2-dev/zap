using System.Text.Json.Nodes;
using Svitlograph.Core;
using Svitlograph.Ui;

namespace Svitlograph.Widgets;

/// Adaptive Card JSON for the Widgets board (panel 11). Values are written straight into the card; data stays "{}".
public static class Cards
{
    static JsonObject Card(uint bg, params JsonNode?[] body) => new()
    {
        ["type"] = "AdaptiveCard",
        ["$schema"] = "http://adaptivecards.io/schemas/adaptive-card.json",
        ["version"] = "1.5",
        ["backgroundImage"] = new JsonObject { ["url"] = BarImage.Swatch(bg), ["fillMode"] = "cover" },
        ["body"] = new JsonArray(body.Where(b => b != null).ToArray()),
    };

    static JsonObject Text(string text, Pal p, string size = "default", string weight = "default", bool subtle = false,
        bool wrap = true, string? spacing = null, int? maxLines = null, uint? on = null)
    {
        var o = new JsonObject
        {
            ["type"] = "TextBlock",
            ["text"] = text,
            ["size"] = size,
            ["weight"] = weight,
            ["wrap"] = wrap,
            ["isSubtle"] = subtle,
            ["color"] = (on is { } c ? IsDark(c) : p.Dark) ? "light" : "dark",
        };
        if (spacing != null) o["spacing"] = spacing;
        if (maxLines != null) o["maxLines"] = maxLines;
        return o;
    }

    /// Whether a card colour is dark enough for light text.
    static bool IsDark(uint bg)
    {
        double r = (bg >> 16 & 255) / 255.0, g = (bg >> 8 & 255) / 255.0, b = (bg & 255) / 255.0;
        return 0.2126 * r + 0.7152 * g + 0.0722 * b < 0.5;
    }

    static JsonObject Image(string uri, string alt, string? spacing = "small") => new()
    {
        ["type"] = "Image",
        ["url"] = uri,
        ["altText"] = alt,
        ["size"] = "stretch",
        ["spacing"] = spacing,
    };

    static JsonObject Execute(string verb) => new() { ["type"] = "Action.Execute", ["verb"] = verb };

    static JsonObject Columns(params JsonObject[] cols) => new() { ["type"] = "ColumnSet", ["columns"] = new JsonArray(cols) };

    static JsonObject Column(string width, params JsonNode[] items) => new()
    {
        ["type"] = "Column", ["width"] = width, ["items"] = new JsonArray(items), ["verticalContentAlignment"] = "center",
    };

    public static string Title(SavedAddress a) => $"Світлограф · {a.Title}";

    /// The status card for one address at one size.
    public static string Status(SavedAddress a, string size, Pal p, DateTimeOffset now)
    {
        var d = DataService.Instance;
        var s = d.ScheduleFor(a);
        var st = s?.Status(now) ?? NowStatus.None;
        uint bg = st.Power switch
        {
            Power.Off => p.Ec,
            Power.Maybe => Pal.Rgb(Pal.Mix(p.Yellow, p.Card, 0.34)),
            _ => p.Card,
        };
        uint ink = st.Power == Power.Off ? p.OnEc : p.On;
        bool darkBg = IsDark(bg);

        string sub = s is null ? "Графік ще не завантажено"
            : st.Power is null ? "Графік на сьогодні ще не опубліковано" : st.Sub(now);
        if (d.Offline && d.HasData) sub += $" · дані за {Texts.DataTime(d.Cache.FetchedAt, now)}";

        var header = Columns(
            Column("stretch", Text(Title(a), p, "small", subtle: true, wrap: false, on: bg)),
            Column("auto", Text(a.Queue, p, "small", "bolder", on: bg)));
        var state = Text(st.Label, p, size == "small" ? "large" : "extraLarge", "bolder", spacing: "small", wrap: false, on: bg);
        var subline = Text(sub, p, "small", spacing: "none", maxLines: 2, on: bg);
        var today = s?.TodayOf(now);
        var tomorrow = s?.TomorrowOf(now);
        int barW = size == "small" ? 260 : 320;
        var todayBar = Image(BarImage.DataUri(today, p, now, bg, barW, 12), "Сьогодні", "medium");

        if (size == "small")
            return Wrap(Card(bg, header, state, subline, todayBar), a, size);

        string Times(DaySchedule? day, DateTimeOffset? at) =>
            day is null ? "Графік ще не опубліковано"
            : day.OffIntervals().Count == 0 ? "Без відключень"
            : string.Join(", ", day.OffIntervals().Where(r => at is null || r.ToSlot * 30 > Kyiv.MinuteOfDay(at.Value))
                .Select(r => r.Power == Power.Maybe ? $"{r.Range} можливе" : r.Range)) is { Length: > 0 } t ? t : "Відключень більше немає";

        var dayRow = (string name, DaySchedule? day, DateTimeOffset? at) => Columns(
            Column("auto", Text(name, p, "small", "bolder", on: bg)),
            Column("stretch", new JsonObject
            {
                ["type"] = "TextBlock", ["text"] = Times(day, at), ["size"] = "small", ["isSubtle"] = true,
                ["horizontalAlignment"] = "right", ["wrap"] = false, ["color"] = darkBg ? "light" : "dark",
            }));

        var tRow = dayRow("Сьогодні", today, now);
        tRow["spacing"] = "medium";
        var mRow = dayRow("Завтра", tomorrow, null);
        mRow["spacing"] = "medium";
        var tomorrowBar = tomorrow is null ? null : Image(BarImage.DataUri(tomorrow, p, null, bg, barW, 12), "Завтра");

        if (size == "medium")
            return Wrap(Card(bg, header, state, subline, tRow, Image(BarImage.DataUri(today, p, now, bg, barW, 12), "Сьогодні"), mRow, tomorrowBar), a, size);

        var foot = Text(d.Offline && d.HasData
            ? $"Офлайн · дані за {Texts.DataTime(d.Cache.FetchedAt, now)}. {Texts.Source}."
            : d.HasData ? $"Оновлено о {Kyiv.Hhmm(d.Cache.FetchedAt)}. {Texts.Source}." : Texts.Source,
            p, "small", subtle: true, spacing: "medium", maxLines: 2, on: bg);
        var ticks = Columns(
            Column("stretch", Text("00", p, "small", subtle: true, on: bg)),
            Column("stretch", new JsonObject { ["type"] = "TextBlock", ["text"] = "12", ["size"] = "small", ["isSubtle"] = true, ["horizontalAlignment"] = "center", ["color"] = darkBg ? "light" : "dark" }),
            Column("stretch", new JsonObject { ["type"] = "TextBlock", ["text"] = "24", ["size"] = "small", ["isSubtle"] = true, ["horizontalAlignment"] = "right", ["color"] = darkBg ? "light" : "dark" }));
        ticks["spacing"] = "none";
        return Wrap(Card(bg, header, state, subline, tRow, Image(BarImage.DataUri(today, p, now, bg, barW, 12), "Сьогодні"), ticks,
            mRow, tomorrowBar, foot), a, size);
    }

    static string Wrap(JsonObject card, SavedAddress? a, string? size)
    {
        card["selectAction"] = Execute("open");
        return Fill(card, size).ToJsonString();
    }

    /// The board centres a card that is shorter than the widget and leaves the rest in its own grey,
    /// so the card is made at least as tall as each size (at 100 % scale: ~146, ~300, ~460 px).
    static JsonObject Fill(JsonObject card, string? size)
    {
        var h = size switch { "small" => 150, "medium" => 304, "large" => 464, _ => 0 };
        if (h > 0) card["minHeight"] = $"{h}px";
        return card;
    }

    public static string Message(string title, string text, Pal p, string verb, string? size = null)
    {
        var card = Card(p.Card,
            Text("Світлограф", p, "small", subtle: true, on: p.Card),
            Text(title, p, "medium", "bolder", spacing: "small", on: p.Card),
            Text(text, p, "small", on: p.Card));
        card["selectAction"] = Execute(verb);
        return Fill(card, size).ToJsonString();
    }

    /// Customize view: which saved address this widget shows.
    public static string Customize(IReadOnlyList<SavedAddress> list, string? current, Pal p, string? size = null)
    {
        if (list.Count == 0)
            return Message("Немає адрес", "Додайте адресу в Світлографі, і віджет покаже її графік.", p, "add", size);
        var choices = new JsonArray(list.Select(a => (JsonNode)new JsonObject
        {
            ["title"] = a.Detail.Length > 0 && a.Title != a.Detail ? $"{a.Title} · {a.Detail}" : a.Title,
            ["value"] = a.Id,
        }).ToArray());
        var card = Card(p.Card,
            Text("Яку адресу показувати?", p, "medium", "bolder", on: p.Card),
            new JsonObject
            {
                ["type"] = "Input.ChoiceSet", ["id"] = "address", ["style"] = "expanded",
                // A deleted address is no longer a choice: preselect the first one instead.
                ["value"] = list.Any(a => a.Id == current) ? current : list[0].Id, ["choices"] = choices,
            });
        card["actions"] = new JsonArray(
            new JsonObject { ["type"] = "Action.Execute", ["title"] = "Зберегти", ["verb"] = "save", ["style"] = "positive" },
            new JsonObject { ["type"] = "Action.Execute", ["title"] = "Скасувати", ["verb"] = "cancel" });
        return Fill(card, size).ToJsonString();
    }
}
