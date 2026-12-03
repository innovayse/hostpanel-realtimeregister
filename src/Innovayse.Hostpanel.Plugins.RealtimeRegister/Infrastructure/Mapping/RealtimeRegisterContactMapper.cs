using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Mapping;

/// <summary>
/// Turns a contact of the plugin into the body the API creates it from, and a contact the API holds back.
/// </summary>
internal static class RealtimeRegisterContactMapper
{
    /// <summary>Builds the body that creates a contact.</summary>
    /// <param name="contact">The contact. Personal data.</param>
    /// <returns>The body; an empty organization or state is left out.</returns>
    public static RealtimeRegisterContactWire ToWire(RealtimeRegisterContact contact)
    {
        return new RealtimeRegisterContactWire(
            contact.Name,
            contact.Organization,
            contact.AddressLines.ToList<string?>(),
            contact.PostalCode,
            contact.City,
            contact.State,
            contact.Country,
            contact.Email,
            contact.Voice);
    }

    /// <summary>Reads a contact the API holds.</summary>
    /// <param name="operation">The name of the operation, for the message of a failure.</param>
    /// <param name="wire">The contact as the API answered it.</param>
    /// <returns>The contact.</returns>
    /// <exception cref="RealtimeRegisterUnexpectedReplyException">
    /// A member the API documents as required is missing.
    /// </exception>
    public static RealtimeRegisterContact FromWire(string operation, RealtimeRegisterContactWire wire)
    {
        if (wire.Name is null
            || wire.PostalCode is null
            || wire.City is null
            || wire.Country is null
            || wire.Email is null
            || wire.Voice is null)
        {
            throw new RealtimeRegisterUnexpectedReplyException(operation, "the contact misses a required member");
        }

        return new RealtimeRegisterContact(
            wire.Name,
            string.IsNullOrEmpty(wire.Organization) ? null : wire.Organization,
            (wire.AddressLine ?? []).OfType<string>().ToList(),
            wire.PostalCode,
            wire.City,
            string.IsNullOrEmpty(wire.State) ? null : wire.State,
            wire.Country,
            wire.Email,
            wire.Voice);
    }
}
