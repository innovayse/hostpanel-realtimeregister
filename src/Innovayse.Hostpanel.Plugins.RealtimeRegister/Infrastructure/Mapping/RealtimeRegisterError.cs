using System.Net;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Mapping;

/// <summary>
/// What a refused call says in the parts the plugin may act on: the HTTP status and the error type. The message text of
/// the API is not here on purpose, because it can echo what the caller sent in the request.
/// </summary>
/// <param name="Status">The HTTP status of the answer.</param>
/// <param name="Type">The error type, or null when the answer carries none or one of an unexpected shape.</param>
internal sealed record RealtimeRegisterError(HttpStatusCode Status, string? Type);
