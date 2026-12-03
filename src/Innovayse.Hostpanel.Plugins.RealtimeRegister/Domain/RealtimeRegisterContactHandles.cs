namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>The handles a domain points at: the registrant and one contact for each other role.</summary>
/// <param name="Registrant">The handle of the registrant.</param>
/// <param name="Admin">The handle of the administrative contact.</param>
/// <param name="Tech">The handle of the technical contact.</param>
/// <param name="Billing">The handle of the billing contact.</param>
internal sealed record RealtimeRegisterContactHandles(string Registrant, string Admin, string Tech, string Billing)
{
    /// <summary>Lists the contacts of the roles besides the registrant, as the API takes them.</summary>
    /// <returns>One entry per role.</returns>
    public IReadOnlyList<RealtimeRegisterDomainContact> RoleContacts()
    {
        return
        [
            new RealtimeRegisterDomainContact(RealtimeRegisterContactRoles.Admin, Admin),
            new RealtimeRegisterDomainContact(RealtimeRegisterContactRoles.Billing, Billing),
            new RealtimeRegisterDomainContact(RealtimeRegisterContactRoles.Tech, Tech),
        ];
    }

    /// <summary>Tells whether a domain already points at exactly these contacts.</summary>
    /// <param name="info">What the account holds for the domain.</param>
    /// <returns>
    /// True when the registrant is this one and each of the three roles has this contact and no other.
    /// </returns>
    public bool AreHeldBy(RealtimeRegisterDomainInfo info)
    {
        return info.Registrant == Registrant
            && RoleIs(info, RealtimeRegisterContactRoles.Admin, Admin)
            && RoleIs(info, RealtimeRegisterContactRoles.Billing, Billing)
            && RoleIs(info, RealtimeRegisterContactRoles.Tech, Tech);
    }

    /// <summary>Tells whether one role of a domain holds exactly the given contact.</summary>
    /// <param name="info">What the account holds for the domain.</param>
    /// <param name="role">The role word.</param>
    /// <param name="handle">The wanted handle.</param>
    /// <returns>True when the role has this handle and no other.</returns>
    private static bool RoleIs(RealtimeRegisterDomainInfo info, string role, string handle)
    {
        var held = info.Contacts.Where(contact => contact.Role == role).Select(contact => contact.Handle).ToList();
        return held.Count == 1 && held[0] == handle;
    }
}
