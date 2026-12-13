using F1App.Domain;

namespace F1App.Telemetry.Providers;

internal static class FetchResultForwarding
{
    public static FetchResult<TOut> ForwardNonValue<TIn, TOut>(FetchResult<TIn> result) => result switch
    {
        NothingPublished missing => missing,
        HttpFailure failure => failure,
        RateLimited limited => limited,
        _ => throw new ArgumentException("Expected a non-value fetch result.", nameof(result)),
    };
}
