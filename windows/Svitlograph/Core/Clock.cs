namespace Svitlograph.Core;

public sealed class ClockState
{
    /// Server time minus the PC's UTC clock, in seconds; 0 when the PC is within the tolerance.
    public double OffsetSeconds { get; set; }
    /// When the offset was last measured (PC UTC clock).
    public DateTimeOffset MeasuredAt { get; set; }
}

/// The app's "now". It is the PC's UTC clock, corrected by the Date header of our own HTTP responses
/// (zoe.com.ua, the address table) when the PC is off by more than two minutes. The PC's clock is never changed.
/// The offset is kept in LocalState so the widget process and a restart start from it.
public static class Clock
{
    public const string File = "clock.json";
    static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(2);

    static readonly object Gate = new();
    static TimeSpan _offset = Load();
    static DateTime _stamp = Store.Stamp(File);
    static DateTime _checkedAt;

    public static TimeSpan Offset
    {
        get { ReloadIfChanged(); return _offset; }
    }

    /// The PC's own UTC clock (in Debug builds debug.json can pretend it is off).
    public static DateTimeOffset PcUtc => DateTimeOffset.UtcNow + TimeSpan.FromSeconds(DebugOptions.Current.PcClockSkewSeconds);

    /// The corrected current instant.
    public static DateTimeOffset Now => PcUtc + Offset;

    /// A corrected instant expressed on the PC's own clock (what Windows schedules against).
    public static DateTimeOffset ToSystem(DateTimeOffset t) => t - Offset - (PcUtc - DateTimeOffset.UtcNow);

    /// Feed one HTTP response: its Date header and when the request was sent and answered (PC UTC clock).
    public static void Observe(DateTimeOffset? serverDate, DateTimeOffset sent, DateTimeOffset received)
    {
        if (serverDate is not { } server) return;
        var rtt = received - sent;
        if (rtt < TimeSpan.Zero || rtt > TimeSpan.FromSeconds(20)) return; // too slow to trust
        // The header has one-second resolution and is stamped somewhere inside the round trip.
        var diff = server + TimeSpan.FromSeconds(0.5) - (sent + rtt / 2);
        var next = diff.Duration() > Tolerance ? TimeSpan.FromSeconds(Math.Round(diff.TotalSeconds)) : TimeSpan.Zero;
        bool changed;
        lock (Gate)
        {
            changed = (next - _offset).Duration() > TimeSpan.FromSeconds(5);
            if (!changed && PcUtc - LastMeasured < TimeSpan.FromHours(6)) return;
            if (changed)
                Log.Write(next == TimeSpan.Zero
                    ? $"clock: PC clock is right again (was {Describe(_offset)})"
                    : $"clock: PC clock is {Describe(next)}; using server time");
            _offset = next;
            LastMeasured = PcUtc;
            Store.Save(File, new ClockState { OffsetSeconds = next.TotalSeconds, MeasuredAt = LastMeasured });
            _stamp = Store.Stamp(File);
        }
        if (changed) Changed?.Invoke();
    }

    static string Describe(TimeSpan offset) =>
        $"{offset.Duration():h' h 'm' min 's' s'} {(offset > TimeSpan.Zero ? "slow" : "fast")}";

    /// Raised when the offset changes (scheduled notifications must be rebuilt then).
    public static event Action? Changed;

    static DateTimeOffset LastMeasured;

    static TimeSpan Load()
    {
        var s = Store.Load<ClockState>(File);
        LastMeasured = s.MeasuredAt;
        return TimeSpan.FromSeconds(s.OffsetSeconds);
    }

    /// The other process may have measured it: re-read the file at most every 30 s.
    static void ReloadIfChanged()
    {
        var n = DateTime.UtcNow;
        if ((n - _checkedAt).Duration() < TimeSpan.FromSeconds(30)) return;
        _checkedAt = n;
        var st = Store.Stamp(File);
        if (st == _stamp) return;
        lock (Gate) { _stamp = st; _offset = Load(); }
    }
}
