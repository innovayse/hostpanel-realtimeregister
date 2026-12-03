namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>The answer of a transfer and of the transfer information.</summary>
/// <param name="DomainName">The domain name.</param>
/// <param name="Status">The status word of the transfer.</param>
/// <param name="Type">The direction: <c>IN</c> or <c>OUT</c>.</param>
/// <param name="ProcessId">The id of the process that runs the transfer.</param>
/// <param name="ExpiryDate">The expiry after the transfer, or null.</param>
internal sealed record RealtimeRegisterTransferStatusWire(
    string? DomainName,
    string? Status,
    string? Type,
    long? ProcessId,
    DateTimeOffset? ExpiryDate);
