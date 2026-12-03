namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>
/// A contact as the API reads and creates it. Only the documented members the plugin uses are named; a null member is
/// not written. It carries personal data and is never logged.
/// </summary>
/// <param name="Name">The full name.</param>
/// <param name="Organization">The organization, or null.</param>
/// <param name="AddressLine">The address lines, one to three.</param>
/// <param name="PostalCode">The postal code.</param>
/// <param name="City">The city.</param>
/// <param name="State">The state or region, or null.</param>
/// <param name="Country">The ISO 3166 alpha-2 country code.</param>
/// <param name="Email">The e-mail address.</param>
/// <param name="Voice">The phone, as <c>+CC.NNNN</c>.</param>
internal sealed record RealtimeRegisterContactWire(
    string? Name,
    string? Organization,
    IReadOnlyList<string?>? AddressLine,
    string? PostalCode,
    string? City,
    string? State,
    string? Country,
    string? Email,
    string? Voice);
