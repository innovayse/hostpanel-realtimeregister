namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>One entry of the <c>contacts</c> list of a domain: a role and the handle of its contact.</summary>
/// <param name="Role">The role word: <c>ADMIN</c>, <c>BILLING</c> or <c>TECH</c>.</param>
/// <param name="Handle">The handle of the contact.</param>
internal sealed record RealtimeRegisterDomainContactWire(string? Role, string? Handle);
