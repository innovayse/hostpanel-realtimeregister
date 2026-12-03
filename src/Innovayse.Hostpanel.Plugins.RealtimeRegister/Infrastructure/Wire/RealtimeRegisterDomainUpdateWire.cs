namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>The body of a domain update; a null member is not written, so the API leaves that part as it is.</summary>
/// <param name="Ns">The complete list of nameservers, or null.</param>
/// <param name="AutoRenew">The automatic renewal, or null.</param>
/// <param name="PrivacyProtect">The privacy protection, or null.</param>
/// <param name="Status">The complete list of status words, or null.</param>
/// <param name="Registrant">The handle of the registrant, or null.</param>
/// <param name="Contacts">The contacts of the other roles, or null.</param>
internal sealed record RealtimeRegisterDomainUpdateWire(
    IReadOnlyList<string>? Ns,
    bool? AutoRenew,
    bool? PrivacyProtect,
    IReadOnlyList<string>? Status,
    string? Registrant,
    IReadOnlyList<RealtimeRegisterDomainContactWire>? Contacts);
