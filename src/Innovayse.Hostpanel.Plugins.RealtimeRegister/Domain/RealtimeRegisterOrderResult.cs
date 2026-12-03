namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>What Realtime Register answered to an order it accepted: a registration, a transfer or a renewal.</summary>
/// <param name="Completed">
/// True when the order is done (201 Created for a registration, 200 OK for a transfer or a renewal); false when it was
/// accepted and runs on (202 Accepted).
/// </param>
/// <param name="ExpiresAt">The expiry the answer names, or null when it names none.</param>
internal sealed record RealtimeRegisterOrderResult(bool Completed, DateTimeOffset? ExpiresAt);
