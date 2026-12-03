using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;

/// <summary>
/// The operation about the account itself: whether the host can reach Realtime Register with the saved key.
/// </summary>
internal sealed class RealtimeRegisterAccountOperations
{
    /// <summary>The calls to Realtime Register.</summary>
    private readonly IRealtimeRegisterApi _api;

    /// <summary>Where a failed test is recorded, by exception type only.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterAccountOperations"/> class.</summary>
    /// <param name="api">The calls to Realtime Register.</param>
    /// <param name="logger">Where a failed test is recorded.</param>
    public RealtimeRegisterAccountOperations(IRealtimeRegisterApi api, ILogger logger)
    {
        _api = api;
        _logger = logger;
    }

    /// <summary>
    /// Tests the connection by reading the credit of the customer, which changes nothing. A registrar that cannot be
    /// reached is the answer this operation exists to give, so it is an outcome here and not an exception; a cancelled
    /// call still throws.
    /// </summary>
    /// <param name="context">The account to test.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Connected when the API accepts the key for the customer, not configured when the handle or the key is missing or
    /// unusable or the test mode and the address disagree, authentication failed when the API refuses the key or the
    /// customer, otherwise unreachable.
    /// </returns>
    public async Task<PanelConnectionTestResult> TestConnectionAsync(
        RegistrarTestConnectionContext context,
        CancellationToken ct)
    {
        if (RealtimeRegisterConnection.TryCreate(context.Connection) is not { } connection)
        {
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured);
        }

        try
        {
            var reply = await _api.ProbeAsync(connection, ct);
            return reply.Failure switch
            {
                null => PanelConnectionTestResult.Connected(null, null),
                RealtimeRegisterFailure.AccessDenied or RealtimeRegisterFailure.NotFound =>
                    PanelConnectionTestResult.Failed(PanelConnectionOutcome.AuthenticationFailed),
                _ => PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable),
            };
        }
        catch (Exception exception) when (exception is RealtimeRegisterUnavailableException
            or RealtimeRegisterUnexpectedReplyException)
        {
            // Only the type is logged: it already says what went wrong, and nothing else may reach the log line.
            _logger.LogWarning(
                "The Realtime Register connection test failed with {ExceptionType}.",
                exception.GetType().Name);
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable);
        }
    }
}
