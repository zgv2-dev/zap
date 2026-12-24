using System.Security;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace Svitlograph.Core;

/// "Дім: о 17:00 вимкнуть світло" notifications, scheduled with Windows so they fire even if the app was closed.
/// Rebuilt after every refresh and settings change.
public static class Notifier
{
    const string Group = "outage";

    public static void Reschedule()
    {
        try
        {
            var notifier = ToastNotificationManager.CreateToastNotifier();
            foreach (var t in notifier.GetScheduledToastNotifications())
                if (t.Group == Group) notifier.RemoveFromSchedule(t);

            var d = DataService.Instance;
            if (!d.Settings.Notify) return;
            var now = DataService.Now;
            int lead = d.LeadMinutes;
            int count = 0;
            foreach (var a in d.Settings.Addresses)
            {
                var s = d.ScheduleFor(a);
                if (s is null) continue;
                foreach (var (start, run, kind) in s.UpcomingOutages(now))
                {
                    var fireAt = start.AddMinutes(-lead);
                    if (fireAt <= now.AddSeconds(5)) continue; // already inside the lead time
                    var tag = $"{a.Id[..8]}{start.ToUnixTimeSeconds() % 100000000}";
                    // Windows fires these by the PC's clock, so shift corrected times back onto it.
                    var toast = new ScheduledToastNotification(Xml(a, start, run, kind, lead), Clock.ToSystem(fireAt))
                    {
                        Group = Group,
                        Tag = tag[..Math.Min(tag.Length, 16)],
                        ExpirationTime = Clock.ToSystem(start.AddMinutes(Math.Max(30, (run.ToSlot - run.FromSlot) * 30))),
                    };
                    notifier.AddToSchedule(toast);
                    count++;
                }
            }
            Log.Write($"notifications scheduled: {count} (lead {lead} min, clock offset {Clock.Offset.TotalSeconds:0} s)");
        }
        catch (Exception e) { Log.Write("notifier: " + e.Message); }
    }

    static XmlDocument Xml(SavedAddress a, DateTimeOffset start, Interval run, Power kind, int lead)
    {
        var at = Kyiv.Hhmm(start);
        string title, body;
        if (kind == Power.Maybe)
        {
            title = $"{a.Title}: о {at} світла може не бути";
            body = $"Можливе відключення {run.Range}, черга {a.Queue}.";
        }
        else
        {
            title = $"{a.Title}: о {at} вимкнуть світло";
            body = $"Відключення {run.Range}, черга {a.Queue}. Ще {Texts.LeadText(lead)[3..]}, щоб зарядити все потрібне.";
        }
        string E(string s) => SecurityElement.Escape(s);
        var xml = $"""
            <toast launch="action=open&amp;address={a.Id}">
              <visual>
                <binding template="ToastGeneric">
                  <text>{E(title)}</text>
                  <text>{E(body)}</text>
                </binding>
              </visual>
              <actions>
                <action content="Відкрити графік" arguments="action=open&amp;address={a.Id}" activationType="foreground" />
                <action content="Закрити" arguments="dismiss" activationType="system" />
              </actions>
            </toast>
            """;
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        return doc;
    }
}
