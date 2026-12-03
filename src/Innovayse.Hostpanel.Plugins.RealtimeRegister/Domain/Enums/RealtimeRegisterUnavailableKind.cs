namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

/// <summary>Why Realtime Register gave no answer the plugin can act on.</summary>
internal enum RealtimeRegisterUnavailableKind
{
    /// <summary>Realtime Register limited the rate of the calls (429, <c>TooManyRequests</c>).</summary>
    RateLimited = 1,

    /// <summary>
    /// Realtime Register or the registry behind it failed to serve the call (5xx, among them
    /// <c>ProviderUnavailable</c>).
    /// </summary>
    ServerError = 2,

    /// <summary>The answer did not finish before the deadline.</summary>
    Timeout = 3,

    /// <summary>The transport could not reach Realtime Register.</summary>
    Unreachable = 4,
}
