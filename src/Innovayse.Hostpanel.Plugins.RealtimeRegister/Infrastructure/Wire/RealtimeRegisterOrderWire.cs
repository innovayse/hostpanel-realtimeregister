namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>The answer of a registration or a renewal: the domain and, when the API knows it, the expiry.</summary>
/// <param name="DomainName">The domain name.</param>
/// <param name="ExpiryDate">When the registration ends, or null.</param>
internal sealed record RealtimeRegisterOrderWire(string? DomainName, DateTimeOffset? ExpiryDate);
