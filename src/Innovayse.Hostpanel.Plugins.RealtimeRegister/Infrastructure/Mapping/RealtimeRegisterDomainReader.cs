using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Mapping;

/// <summary>Turns the domain details and the transfer information of the API into the plugin's own types.</summary>
internal static class RealtimeRegisterDomainReader
{
    /// <summary>The direction word of a transfer into the account.</summary>
    private const string Incoming = "IN";

    /// <summary>The direction word of a transfer out of the account.</summary>
    private const string Outgoing = "OUT";

    /// <summary>Reads the details of a domain.</summary>
    /// <param name="domain">The domain that was asked for.</param>
    /// <param name="wire">The details as the API answered them.</param>
    /// <returns>What the account holds for the domain; missing lists are empty and missing switches are off.</returns>
    public static RealtimeRegisterDomainInfo Read(RealtimeRegisterDomainName domain, RealtimeRegisterDomainWire wire)
    {
        var contacts = (wire.Contacts ?? [])
            .Select(contact => contact is { Role: { } role, Handle: { } handle }
                ? new RealtimeRegisterDomainContact(role, handle)
                : null)
            .OfType<RealtimeRegisterDomainContact>()
            .ToList();
        var nameservers = (wire.Ns ?? [])
            .OfType<string>()
            .Select(server => RealtimeRegisterHostName.Normalize(server) ?? server)
            .ToList();
        return new RealtimeRegisterDomainInfo(
            domain,
            wire.Registrant,
            contacts,
            nameservers,
            (wire.Status ?? []).OfType<string>().ToList(),
            wire.AutoRenew == true,
            wire.PrivacyProtect == true,
            string.IsNullOrEmpty(wire.Authcode) ? null : wire.Authcode,
            wire.ExpiryDate);
    }

    /// <summary>Reads the transfer information of a domain.</summary>
    /// <param name="operation">The name of the operation, for the message of a failure.</param>
    /// <param name="wire">The information as the API answered it.</param>
    /// <returns>The transfer.</returns>
    /// <exception cref="RealtimeRegisterUnexpectedReplyException">
    /// The answer has no process id or a direction the API does not document, so the plugin cannot act on it.
    /// </exception>
    public static RealtimeRegisterTransferInfo ReadTransfer(string operation, RealtimeRegisterTransferStatusWire wire)
    {
        if (wire.ProcessId is not { } processId)
        {
            throw new RealtimeRegisterUnexpectedReplyException(operation, "the transfer has no process id");
        }

        if (wire.Type is not (Incoming or Outgoing))
        {
            throw new RealtimeRegisterUnexpectedReplyException(operation, "the transfer has no documented direction");
        }

        return new RealtimeRegisterTransferInfo(
            RealtimeRegisterStatusWords.TransferStateOf(wire.Status),
            wire.Type == Incoming,
            processId,
            wire.ExpiryDate);
    }
}
