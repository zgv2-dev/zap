using System.Net.Http;
using System.Text;

namespace Svitlograph.Core;

public sealed class HttpFailure(string message) : Exception(message);

/// Plain networking with caches off: the schedule changes several times a day.
public static class Http
{
    const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) SvitloZpWidget/1.0";

    static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        AutomaticDecompression = System.Net.DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
    })
    { Timeout = TimeSpan.FromSeconds(30) };

    public static async Task<string> GetAsync(string url, CancellationToken ct = default)
    {
        DebugOptions.ThrowIfOffline();
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        req.Headers.TryAddWithoutValidation("Cache-Control", "no-cache");
        return await SendAsync(req, ct);
    }

    public static async Task<string> PostFormAsync(string url, IDictionary<string, string> form,
        IDictionary<string, string>? headers = null, CancellationToken ct = default)
    {
        DebugOptions.ThrowIfOffline();
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        if (headers != null) foreach (var (k, v) in headers) req.Headers.TryAddWithoutValidation(k, v);
        var body = string.Join("&", form.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));
        req.Content = new StringContent(body, Encoding.UTF8);
        req.Content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse("application/x-www-form-urlencoded;charset=utf-8");
        return await SendAsync(req, ct);
    }

    static async Task<string> SendAsync(HttpRequestMessage req, CancellationToken ct)
    {
        var sent = Clock.PcUtc;
        using var resp = await Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        try { Clock.Observe(resp.Headers.Date, sent, Clock.PcUtc); }
        catch (Exception e) { Log.Write("clock: " + e.Message); }
        if (!resp.IsSuccessStatusCode) throw new HttpFailure($"HTTP {(int)resp.StatusCode}");
        var bytes = await resp.Content.ReadAsByteArrayAsync(ct);
        if (bytes.Length == 0) throw new HttpFailure("Порожня відповідь сервера");
        return Encoding.UTF8.GetString(bytes);
    }
}
