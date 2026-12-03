namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>A domain name the plugin has checked.</summary>
/// <param name="Name">The name in lower case without a trailing dot, such as <c>example.co.uk</c>.</param>
internal sealed record RealtimeRegisterDomainName(string Name)
{
    /// <summary>Checks a name the host sent.</summary>
    /// <param name="text">The text, possibly null.</param>
    /// <returns>The checked name, or null when the text is not a domain name of ASCII labels.</returns>
    public static RealtimeRegisterDomainName? TryParse(string? text)
    {
        var name = RealtimeRegisterHostName.Normalize(text);
        return name is null ? null : new RealtimeRegisterDomainName(name);
    }
}
