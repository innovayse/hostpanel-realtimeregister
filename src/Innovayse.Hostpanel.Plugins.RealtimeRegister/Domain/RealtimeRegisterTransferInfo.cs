using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>The most recent transfer of a domain, as the transfer information reports it.</summary>
/// <param name="State">Where the transfer stands.</param>
/// <param name="Incoming">True for a transfer into the account; false for one out of it.</param>
/// <param name="ProcessId">The id of the process that runs the transfer.</param>
/// <param name="ExpiresAt">The expiry of the domain after the transfer, or null when the answer names none.</param>
internal sealed record RealtimeRegisterTransferInfo(
    RealtimeRegisterTransferState State,
    bool Incoming,
    long ProcessId,
    DateTimeOffset? ExpiresAt);
