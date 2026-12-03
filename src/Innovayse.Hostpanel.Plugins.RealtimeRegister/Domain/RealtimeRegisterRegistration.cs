namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>A registration, checked and ready to be sent.</summary>
/// <param name="Domain">The domain to register.</param>
/// <param name="Months">The period, in months.</param>
/// <param name="Privacy">Whether privacy protection is wanted.</param>
/// <param name="AutoRenew">Whether the registrar renews the domain by itself.</param>
/// <param name="Nameservers">The nameservers, normalized; empty for the registrar's own.</param>
/// <param name="Handles">The contacts the domain points at, which exist under the customer.</param>
internal sealed record RealtimeRegisterRegistration(
    RealtimeRegisterDomainName Domain,
    int Months,
    bool Privacy,
    bool AutoRenew,
    IReadOnlyList<string> Nameservers,
    RealtimeRegisterContactHandles Handles);
