using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>
/// Realtime Register did not give an answer the plugin can act on: it limited the rate (429), failed or could not reach
/// the registry (5xx), did not answer in time or could not be reached. Whether the call took effect is not known, so
/// the plugin throws and the host retries; every operation reads the registrar before it changes anything, so the retry
/// is safe, and an order is never reported as done. The message names the operation and the status, never the response
/// body or the cause of a transport failure.
/// </summary>
internal sealed class RealtimeRegisterUnavailableException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterUnavailableException"/> class.</summary>
    /// <param name="operation">The name of the operation, one of the documented operation constants.</param>
    /// <param name="kind">Why no answer came.</param>
    /// <param name="status">The HTTP status, or null when no answer arrived.</param>
    public RealtimeRegisterUnavailableException(string operation, RealtimeRegisterUnavailableKind kind, int? status)
        : base(Describe(operation, status))
    {
        Kind = kind;
    }

    /// <summary>Gets why no answer came.</summary>
    public RealtimeRegisterUnavailableKind Kind { get; }

    /// <summary>Writes the message.</summary>
    /// <param name="operation">The operation.</param>
    /// <param name="status">The status, or null.</param>
    /// <returns>The message.</returns>
    private static string Describe(string operation, int? status)
    {
        return status is { } code
            ? $"Realtime Register answered {operation} with HTTP {code} and the result is not known."
            : $"Realtime Register gave no answer to {operation} and the result is not known.";
    }
}
