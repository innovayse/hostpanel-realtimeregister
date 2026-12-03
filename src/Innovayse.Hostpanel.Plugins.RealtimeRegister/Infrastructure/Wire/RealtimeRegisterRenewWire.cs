namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>The body of a renewal.</summary>
/// <param name="Period">The period, in months.</param>
/// <param name="ExpiryDate">
/// The expiry before the renewal, which the API documents as the guard against a repeated renewal; null to leave it
/// out.
/// </param>
internal sealed record RealtimeRegisterRenewWire(int Period, DateTimeOffset? ExpiryDate);
