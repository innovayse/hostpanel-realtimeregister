namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>
/// The member of an error answer the plugin reads: the error type, one of the names the error page lists. The message
/// is not read on purpose, because it can echo what the caller sent.
/// </summary>
/// <param name="Type">The error type, such as <c>ObjectExists</c>.</param>
internal sealed record RealtimeRegisterErrorWire(string? Type);
