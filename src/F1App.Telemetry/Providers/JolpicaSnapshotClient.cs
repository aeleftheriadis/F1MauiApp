using System.Buffers;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace F1App.Telemetry.Providers;

/// <summary>Reads bounded, timestamped snapshots from an enrolled Jolpica Worker.</summary>
public sealed class JolpicaSnapshotClient
{
    private const int MaxEnvelopeBytes = 4 * 1024 * 1024;
    private static readonly SearchValues<char> KeyAlphabet = SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_");
    private readonly HttpClient _http;
    private readonly Uri? _origin;
    private readonly TimeProvider _clock;
    private readonly Func<Task<string?>> _getKey;

    /// <summary>Creates a reader. Use a dedicated HTTP transport with redirects and cookies disabled.</summary>
    public JolpicaSnapshotClient(HttpClient http, Uri? endpoint, TimeProvider clock, Func<Task<string?>> getKey)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(getKey);

        _http = http;
        _origin = IsValidOrigin(endpoint) ? endpoint : null;
        _clock = clock;
        _getKey = getKey;
    }

    /// <summary>Only a bare HTTPS origin is valid; null or invalid configuration disables the reader.</summary>
    public static bool IsValidOrigin(Uri? endpoint) => endpoint is
    {
        IsAbsoluteUri: true, Scheme: "https",
        UserInfo.Length: 0, AbsolutePath: "/", Query.Length: 0, Fragment.Length: 0, Host.Length: > 0,
    };

    /// <summary>A 32-byte enrollment key encoded as unpadded base64url.</summary>
    public static bool IsValidKey(string? key) => key is { Length: 43 } && !key.AsSpan().ContainsAnyExcept(KeyAlphabet);

    internal bool CoversSeason(int season) => _origin is not null && season == _clock.GetUtcNow().Year;

    internal async Task<JolpicaSnapshot?> TryReadAsync(string path, int expectedBodies, CancellationToken cancellationToken)
    {
        if (_origin is null || !Uri.TryCreate(_origin, path, out var target) || target.UserInfo.Length != 0
            || Uri.Compare(_origin, target, UriComponents.SchemeAndServer, UriFormat.UriEscaped, StringComparison.OrdinalIgnoreCase) != 0)
        {
            return null;
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2), _clock);
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellationToken);
        try
        {
            var key = await _getKey().WaitAsync(operation.Token).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsValidKey(key))
            {
                return null;
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, target);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
                operation.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await response.Content.LoadIntoBufferAsync(MaxEnvelopeBytes, operation.Token).ConfigureAwait(false);
            await using var stream = await response.Content.ReadAsStreamAsync(operation.Token).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: operation.Token).ConfigureAwait(false);
            var envelope = document.RootElement;
            if (envelope.ValueKind != JsonValueKind.Object
                || !envelope.TryGetProperty("fetchedAt", out var time) || time.ValueKind != JsonValueKind.String
                || time.GetString() is not { } iso || !iso.EndsWith('Z') || !time.TryGetDateTimeOffset(out var fetchedAt)
                || !envelope.TryGetProperty("bodies", out var bodies) || bodies.ValueKind != JsonValueKind.Array
                || bodies.GetArrayLength() != expectedBodies)
            {
                return null;
            }

            var age = _clock.GetUtcNow() - fetchedAt;
            if (age < TimeSpan.Zero || age >= TimeSpan.FromHours(72))
            {
                return null;
            }

            var payloads = new string[expectedBodies];
            for (var i = 0; i < payloads.Length; i++)
            {
                if (bodies[i].ValueKind != JsonValueKind.String || bodies[i].GetString() is not { Length: > 0 } body)
                {
                    return null;
                }

                payloads[i] = body;
            }

            operation.Token.ThrowIfCancellationRequested();
            return new JolpicaSnapshot(fetchedAt, payloads);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or OperationCanceledException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return null;
        }
    }
}

internal sealed record JolpicaSnapshot(DateTimeOffset FetchedAt, string[] Bodies)
{
    internal T? Parse<T>(int index, JsonTypeInfo<T> typeInfo) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize(Bodies[index], typeInfo);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
