namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>One contact of a domain besides the registrant: the role it has and the handle of the contact.</summary>
/// <param name="Role">
/// The role word, one of <see cref="RealtimeRegisterContactRoles"/> or a word the API added later.
/// </param>
/// <param name="Handle">The handle of the contact under the customer.</param>
internal sealed record RealtimeRegisterDomainContact(string Role, string Handle);
