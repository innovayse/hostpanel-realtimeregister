using System.Net;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Mapping;

/// <summary>
/// Reads the parts of an error answer the plugin may act on. The message text is never read, and a type of an
/// unexpected shape is dropped, so nothing that echoes the caller can reach a decision or a log line.
/// </summary>
internal static class RealtimeRegisterErrorReader
{
    /// <summary>The longest error type the plugin accepts, in characters.</summary>
    private const int MaxTypeLength = 64;

    /// <summary>Reads an error answer.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="body">The body as text; it may be anything when the answer is not the API's.</param>
    /// <returns>The status, and the type when it is shaped like one of the documented error names.</returns>
    public static RealtimeRegisterError Read(HttpStatusCode status, string body)
    {
        var wire = RealtimeRegisterJson.TryRead<RealtimeRegisterErrorWire>(body);
        var type = wire?.Type is { } text && IsType(text) ? text : null;
        return new RealtimeRegisterError(status, type);
    }

    /// <summary>Tells whether a text is shaped like one of the documented error names.</summary>
    /// <param name="text">The text.</param>
    /// <returns>True for 1 to 64 ASCII letters and digits, starting with an upper case letter.</returns>
    private static bool IsType(string text)
    {
        return text.Length is >= RealtimeRegisterLimits.MinLength and <= MaxTypeLength
            && char.IsAsciiLetterUpper(text[0])
            && text.All(char.IsAsciiLetterOrDigit);
    }
}
