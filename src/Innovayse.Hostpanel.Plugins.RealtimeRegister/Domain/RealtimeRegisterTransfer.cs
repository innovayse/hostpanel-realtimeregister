using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>An incoming transfer, checked and ready to be sent.</summary>
/// <param name="Domain">The domain to transfer in.</param>
/// <param name="AuthCode">The authorization code from the current registrar. Secret.</param>
/// <param name="Months">The period the transfer adds, in months.</param>
/// <param name="Privacy">Whether privacy protection is wanted.</param>
/// <param name="Handles">The contacts the domain points at, which exist under the customer.</param>
internal sealed record RealtimeRegisterTransfer(
    RealtimeRegisterDomainName Domain,
    string AuthCode,
    int Months,
    bool Privacy,
    RealtimeRegisterContactHandles Handles)
{
    /// <summary>Prints the record without the authorization code, so the generated ToString never reveals it.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Domain = ").Append(Domain.Name);
        builder.Append(", AuthCode = ").Append(SecretMask.Text);
        builder.Append(", Months = ").Append(Months);
        builder.Append(", Privacy = ").Append(Privacy);
        return true;
    }
}
