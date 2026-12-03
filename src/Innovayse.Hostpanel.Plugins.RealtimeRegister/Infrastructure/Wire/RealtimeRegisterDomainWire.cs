namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>The members of the domain details the plugin reads; the API sends more, which are ignored.</summary>
/// <param name="DomainName">The domain name.</param>
/// <param name="Registrant">The handle of the registrant.</param>
/// <param name="PrivacyProtect">Whether privacy protection is on.</param>
/// <param name="Status">The status words.</param>
/// <param name="Authcode">The authorization code. Secret.</param>
/// <param name="AutoRenew">Whether the domain renews by itself.</param>
/// <param name="Ns">The nameservers.</param>
/// <param name="ExpiryDate">When the registration ends.</param>
/// <param name="Contacts">The contacts of the other roles.</param>
internal sealed record RealtimeRegisterDomainWire(
    string? DomainName,
    string? Registrant,
    bool? PrivacyProtect,
    IReadOnlyList<string?>? Status,
    string? Authcode,
    bool? AutoRenew,
    IReadOnlyList<string?>? Ns,
    DateTimeOffset? ExpiryDate,
    IReadOnlyList<RealtimeRegisterDomainContactWire?>? Contacts);
