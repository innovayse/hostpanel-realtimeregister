namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>The answer of the availability check, as the API documents it.</summary>
/// <param name="Available">Whether the name can be registered now.</param>
/// <param name="Premium">Whether the name is a premium name.</param>
/// <param name="Currency">The currency of the prices of a premium name.</param>
/// <param name="Price">The create price of an available premium name, in cents.</param>
/// <param name="RenewPrice">The renewal price of an available premium name, in cents, when it was asked for.</param>
internal sealed record RealtimeRegisterAvailabilityWire(
    bool? Available,
    bool? Premium,
    string? Currency,
    long? Price,
    long? RenewPrice);
