namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>
/// One change of a domain the account holds, sent as a domain update. A member that is null is left out of the update,
/// so the API leaves that part of the domain as it is.
/// </summary>
/// <param name="Nameservers">The complete list of nameservers, or null to leave them.</param>
/// <param name="AutoRenew">The wanted automatic renewal, or null to leave it.</param>
/// <param name="Privacy">The wanted privacy protection, or null to leave it.</param>
/// <param name="Statuses">The complete list of status words, or null to leave them.</param>
/// <param name="Handles">The registrant and the contacts of the other roles, or null to leave them.</param>
internal sealed record RealtimeRegisterDomainChange(
    IReadOnlyList<string>? Nameservers = null,
    bool? AutoRenew = null,
    bool? Privacy = null,
    IReadOnlyList<string>? Statuses = null,
    RealtimeRegisterContactHandles? Handles = null);
