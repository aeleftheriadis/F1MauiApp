#if DEBUG && FACTS_LOADING_UI_TEST
using System.Collections.Concurrent;
using System.Net;
using F1App.Services;

namespace F1App.Features.Facts;

// A fresh process gets a new directory; the UI test releases each batch with one reply file.
internal sealed class FactsLoadingFixture : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, int> _rounds = new();
    private readonly ConcurrentDictionary<int, byte> _requested = new();
    private readonly string _directory;

    public FactsLoadingFixture()
    {
        var root = Path.Combine(AppDataDirectory.Current, "facts-loading-fixture");
        var run = Guid.NewGuid().ToString("N");
        _directory = Path.Combine(root, run);
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(root, "active"), run);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // The real client sends one request per season per load. Count each URL independently.
        var round = _rounds.AddOrUpdate(request.RequestUri!.AbsolutePath, 1, static (_, previous) => previous + 1);
        var reply = Path.Combine(_directory, $"{round}.reply");
        if (_requested.TryAdd(round, 0))
        {
            File.WriteAllText(Path.Combine(_directory, $"{round}.request"), string.Empty);
        }

        while (!File.Exists(reply))
        {
            await Task.Delay(50, cancellationToken).ConfigureAwait(false);
        }

        var payload = await File.ReadAllTextAsync(reply, cancellationToken).ConfigureAwait(false);
        return payload == "403"
            ? new HttpResponseMessage(HttpStatusCode.Forbidden)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(payload) };
    }
}
#endif
