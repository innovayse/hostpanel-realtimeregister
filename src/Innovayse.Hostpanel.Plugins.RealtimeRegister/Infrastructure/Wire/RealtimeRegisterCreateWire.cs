namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>The body of a registration, with the documented members the plugin sends.</summary>
/// <param name="Customer">The customer handle.</param>
/// <param name="Registrant">The handle of the registrant.</param>
/// <param name="Period">The period, in months.</param>
/// <param name="AutoRenew">Whether the domain renews by itself.</param>
/// <param name="PrivacyProtect">Whether privacy protection is on.</param>
/// <param name="Ns">The nameservers, or null to leave the default nameservers of the registrar.</param>
/// <param name="Contacts">The contacts of the other roles.</param>
internal sealed record RealtimeRegisterCreateWire(
    string Customer,
    string Registrant,
    int Period,
    bool AutoRenew,
    bool PrivacyProtect,
    IReadOnlyList<string>? Ns,
    IReadOnlyList<RealtimeRegisterDomainContactWire> Contacts);
