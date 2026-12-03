using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>What the account holds for one domain, read from the domain details.</summary>
/// <param name="Name">The domain name.</param>
/// <param name="Registrant">The handle of the registrant, or null when the details carry none.</param>
/// <param name="Contacts">The contacts of the other roles; empty when there are none.</param>
/// <param name="Nameservers">The nameservers, normalized; empty when there are none.</param>
/// <param name="Statuses">The status words, as the API writes them; empty when there are none.</param>
/// <param name="AutoRenew">Whether the registrar renews the domain by itself.</param>
/// <param name="Privacy">Whether privacy protection is on.</param>
/// <param name="AuthCode">The authorization code, or null when the details carry none. Secret.</param>
/// <param name="ExpiresAt">When the registration ends, or null when the details carry no date.</param>
internal sealed record RealtimeRegisterDomainInfo(
    RealtimeRegisterDomainName Name,
    string? Registrant,
    IReadOnlyList<RealtimeRegisterDomainContact> Contacts,
    IReadOnlyList<string> Nameservers,
    IReadOnlyList<string> Statuses,
    bool AutoRenew,
    bool Privacy,
    string? AuthCode,
    DateTimeOffset? ExpiresAt)
{
    /// <summary>Gets a value that says whether the registrar lock is on.</summary>
    public bool Locked => RealtimeRegisterStatusWords.IsLocked(Statuses);

    /// <summary>Gets a value that says whether the domain is still waiting for a transfer or a validation.</summary>
    public bool IsPending => RealtimeRegisterStatusWords.IsPending(Statuses);

    /// <summary>Prints the record without the authorization code, so the generated ToString never reveals it.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Name = ").Append(Name.Name);
        builder.Append(", Statuses = ").Append(string.Join(',', Statuses));
        builder.Append(", AutoRenew = ").Append(AutoRenew);
        builder.Append(", Privacy = ").Append(Privacy);
        builder.Append(", AuthCode = ").Append(SecretMask.Text);
        builder.Append(", ExpiresAt = ").Append(ExpiresAt);
        return true;
    }
}
