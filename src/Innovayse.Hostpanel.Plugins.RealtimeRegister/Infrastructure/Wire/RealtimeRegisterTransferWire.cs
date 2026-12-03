namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>
/// The body of an incoming transfer, with the documented members the plugin sends. It carries a secret.
/// </summary>
/// <param name="Customer">The customer handle.</param>
/// <param name="Registrant">The handle of the registrant.</param>
/// <param name="Authcode">The authorization code. Secret.</param>
/// <param name="Period">The period the transfer adds, in months.</param>
/// <param name="PrivacyProtect">Whether privacy protection is on.</param>
/// <param name="Contacts">The contacts of the other roles.</param>
internal sealed record RealtimeRegisterTransferWire(
    string Customer,
    string Registrant,
    string Authcode,
    int Period,
    bool PrivacyProtect,
    IReadOnlyList<RealtimeRegisterDomainContactWire> Contacts);
