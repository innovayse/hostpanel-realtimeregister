using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Mapping;

/// <summary>Builds the bodies of the orders and of the domain update from the plugin's own types.</summary>
internal static class RealtimeRegisterBodyMapper
{
    /// <summary>Builds the body of a registration.</summary>
    /// <param name="customer">The customer handle.</param>
    /// <param name="registration">The registration.</param>
    /// <returns>The body; an empty nameserver list is left out, so the registrar uses its own.</returns>
    public static RealtimeRegisterCreateWire Create(string customer, RealtimeRegisterRegistration registration)
    {
        return new RealtimeRegisterCreateWire(
            customer,
            registration.Handles.Registrant,
            registration.Months,
            registration.AutoRenew,
            registration.Privacy,
            registration.Nameservers.Count > 0 ? registration.Nameservers : null,
            Contacts(registration.Handles));
    }

    /// <summary>Builds the body of an incoming transfer.</summary>
    /// <param name="customer">The customer handle.</param>
    /// <param name="transfer">The transfer.</param>
    /// <returns>The body. It carries the authorization code and is never logged.</returns>
    public static RealtimeRegisterTransferWire Transfer(string customer, RealtimeRegisterTransfer transfer)
    {
        return new RealtimeRegisterTransferWire(
            customer,
            transfer.Handles.Registrant,
            transfer.AuthCode,
            transfer.Months,
            transfer.Privacy,
            Contacts(transfer.Handles));
    }

    /// <summary>Builds the body of a domain update.</summary>
    /// <param name="change">The change.</param>
    /// <returns>The body; every member the change leaves alone is left out.</returns>
    public static RealtimeRegisterDomainUpdateWire Update(RealtimeRegisterDomainChange change)
    {
        return new RealtimeRegisterDomainUpdateWire(
            change.Nameservers,
            change.AutoRenew,
            change.Privacy,
            change.Statuses,
            change.Handles?.Registrant,
            change.Handles is { } handles ? Contacts(handles) : null);
    }

    /// <summary>Builds the contact list of the roles besides the registrant.</summary>
    /// <param name="handles">The handles.</param>
    /// <returns>One entry per role.</returns>
    private static IReadOnlyList<RealtimeRegisterDomainContactWire> Contacts(RealtimeRegisterContactHandles handles)
    {
        return handles.RoleContacts()
            .Select(contact => new RealtimeRegisterDomainContactWire(contact.Role, contact.Handle))
            .ToList();
    }
}
