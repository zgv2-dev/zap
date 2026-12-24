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

    /// The board already shows "Світлограф" in its own header, so the card names only the address.
    public static string Title(SavedAddress a) => a.Title;

    /// The queue badge, left out when the title is already "Черга 3.1".
    static string Badge(SavedAddress a) => a.Name.Length == 0 && a.Place.Length == 0 ? "" : a.Queue;

    /// The status card for one address. The widget is offered in the small size only: medium and large
    /// left a third to a half of the card empty. A widget still placed at an old size gets the same card,
    /// stretched to fill it.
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

        string sub = s is null ? "Графік ще не завантажено"
            : st.Power is null ? "Графік на сьогодні ще не опубліковано" : st.Sub(now);
        if (d.Offline && d.HasData) sub += $" · дані за {Texts.DataTime(d.Cache.FetchedAt, now)}";

        var header = Columns(
            Column("stretch", Text(Title(a), p, "small", subtle: true, wrap: false, on: bg)),
            Column("auto", Text(Badge(a), p, "small", "bolder", on: bg)));
        var state = Text(st.Label, p, "large", "bolder", spacing: "small", wrap: false, on: bg);
        var subline = Text(sub, p, "small", spacing: "none", maxLines: 2, on: bg);
        var todayBar = Image(BarImage.DataUri(s?.TodayOf(now), p, now, bg, 260, 12), "Сьогодні", "medium");
        if (size == "small")
            return Wrap(Card(bg, header, state, subline, todayBar), a, size);
        // Placed before this version at medium or large, which the board can no longer switch away from.
        var note = Text("Цей розмір більше не підтримується. Щоб віджет став компактним, видаліть його (⋯ → Remove) і додайте знову.",
            p, "small", subtle: true, spacing: "extraLarge", on: bg);
        return Wrap(Card(bg, header, state, subline, todayBar, note), a, size);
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
            Text(title, p, "medium", "bolder", on: p.Card),
            Text(text, p, "small", on: p.Card));
        card["selectAction"] = Execute(verb);
        return Fill(card, size).ToJsonString();
    }

    /// Customize view: which saved address this widget shows.
    public static string Customize(IReadOnlyList<SavedAddress> list, string? current, Pal p, string? size = null)
    {
        if (list.Count == 0)
            return Message("Немає адрес", "Додайте адресу в Світлографі, і віджет покаже її графік.", p, "add", size);
        bool small = size is null or "small";
        var choices = new JsonArray(list.Select(a => (JsonNode)new JsonObject
        {
            // The small tile has room for a drop-down, not a radio list with details.
            ["title"] = small ? a.Title : a.Detail.Length > 0 && a.Title != a.Detail ? $"{a.Title} · {a.Detail}" : a.Title,
            ["value"] = a.Id,
        }).ToArray());
        var card = Card(p.Card,
            Text("Яку адресу показувати?", p, small ? "default" : "medium", "bolder", on: p.Card),
            new JsonObject
            {
                ["type"] = "Input.ChoiceSet", ["id"] = "address", ["style"] = small ? "compact" : "expanded",
                // A deleted address is no longer a choice: preselect the first one instead.
                ["value"] = list.Any(a => a.Id == current) ? current : list[0].Id, ["choices"] = choices,
            });
        card["actions"] = new JsonArray(
            new JsonObject { ["type"] = "Action.Execute", ["title"] = "Зберегти", ["verb"] = "save", ["style"] = "positive" },
            new JsonObject { ["type"] = "Action.Execute", ["title"] = "Скасувати", ["verb"] = "cancel" });
        return Fill(card, size).ToJsonString();
    }
}
