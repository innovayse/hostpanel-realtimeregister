using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>
/// The four contacts a domain gets: the registrant and one each for the administrative, technical and billing role.
/// Personal data: every member prints masked.
/// </summary>
/// <param name="Registrant">The registrant contact.</param>
/// <param name="Admin">The administrative contact.</param>
/// <param name="Tech">The technical contact.</param>
/// <param name="Billing">The billing contact.</param>
internal sealed record RealtimeRegisterRoleContacts(
    RealtimeRegisterContact Registrant,
    RealtimeRegisterContact Admin,
    RealtimeRegisterContact Tech,
    RealtimeRegisterContact Billing)
{
    /// <summary>
    /// Builds the four contacts from what the host sent. A role the host has no contact for gets the registrant.
    /// </summary>
    /// <param name="registrant">The registrant contact.</param>
    /// <param name="roles">The contacts of the other roles, as the host sent them.</param>
    /// <returns>The four contacts, or null when one of them misses a field the API requires.</returns>
    public static RealtimeRegisterRoleContacts? TryOf(RegistrarContact registrant, RegistrarRoleContacts roles)
    {
        var owner = RealtimeRegisterContact.TryFrom(registrant);
        var admin = RealtimeRegisterContact.TryFrom(roles.AdminOr(registrant));
        var tech = RealtimeRegisterContact.TryFrom(roles.TechnicalOr(registrant));
        var billing = RealtimeRegisterContact.TryFrom(roles.BillingOr(registrant));
        return owner is null || admin is null || tech is null || billing is null
            ? null
            : new RealtimeRegisterRoleContacts(owner, admin, tech, billing);
    }

    /// <summary>Lists the contacts that must exist under the customer, each once.</summary>
    /// <returns>The distinct contacts, by handle.</returns>
    public IReadOnlyList<RealtimeRegisterContact> Distinct()
    {
        return new[] { Registrant, Admin, Tech, Billing }
            .DistinctBy(contact => contact.Handle, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Gets the handles the domain must point at.</summary>
    /// <returns>The handles of the four contacts.</returns>
    public RealtimeRegisterContactHandles Handles()
    {
        return new RealtimeRegisterContactHandles(Registrant.Handle, Admin.Handle, Tech.Handle, Billing.Handle);
    }
}
