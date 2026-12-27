#if DEBUG && DEVICE_UI_FIXTURE
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace F1App.Services;

/// <summary>
/// Debug-only HTTP fixture: a request whose URL contains a line of <c>device-fixture/rules.txt</c> is held until
/// the harness writes <c>device-fixture/hold/rule&lt;n&gt;-&lt;round&gt;.reply</c>; every other request goes to the
/// network unchanged.
/// </summary>
internal sealed class DeviceHttpFixture : HttpMessageHandler
{
    private readonly HttpMessageInvoker _inner = new(new HttpClientHandler());
    private readonly string _root = Path.Combine(AppDataDirectory.Current, "device-fixture");
    private readonly ConcurrentDictionary<int, int> _counts = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.ToString();
        var rules = ReadRules();
        var index = rules.FindIndex(rule => url.Contains(rule, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return await _inner.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }

        var round = _counts.AddOrUpdate(index, 1, static (_, previous) => previous + 1);
        var hold = Path.Combine(_root, "hold");
        Directory.CreateDirectory(hold);
        var name = $"rule{index}-{round}";
        File.WriteAllText(Path.Combine(hold, name + ".request"), $"{request.Method} {url}");
        var reply = Path.Combine(hold, name + ".reply");
        var deadline = DateTime.UtcNow.AddSeconds(90);
        while (!File.Exists(reply))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException($"device fixture: no reply for {url}");
            }

            await Task.Delay(100, cancellationToken).ConfigureAwait(false);
        }

        using var document = JsonDocument.Parse(await ReadReplyAsync(reply, cancellationToken).ConfigureAwait(false));
        var element = document.RootElement;
        if (element.TryGetProperty("networkError", out _))
        {
            throw new HttpRequestException("device fixture: simulated network error");
        }

        var status = (HttpStatusCode)element.GetProperty("status").GetInt32();
        var body = element.TryGetProperty("body", out var value) ? value.GetString() ?? string.Empty : string.Empty;
        var response = new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        if (element.TryGetProperty("retryAfterSeconds", out var retry))
        {
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(retry.GetInt32()));
        }

        return response;
    }

    private async Task<string> ReadReplyAsync(string reply, CancellationToken cancellationToken)
    {
        // The harness writes the reply through a temp file and rename, but a read can still race it on Windows.
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await File.ReadAllTextAsync(reply, cancellationToken).ConfigureAwait(false);
            }
            catch (IOException) when (attempt < 5)
            {
                await Task.Delay(50, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private List<string> ReadRules()
    {
        var path = Path.Combine(_root, "rules.txt");
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            return [.. File.ReadAllLines(path).Select(static line => line.Trim()).Where(static line => line.Length > 0)];
        }
        catch (IOException)
        {
            return [];
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _inner.Dispose();
        }

        base.Dispose(disposing);
    }
}
#endif
