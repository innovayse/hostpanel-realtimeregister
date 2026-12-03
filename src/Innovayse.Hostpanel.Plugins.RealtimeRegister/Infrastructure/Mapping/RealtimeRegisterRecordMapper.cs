using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Mapping;

/// <summary>
/// Turns the records of a zone as the API writes them into the plugin's own records and back, unchanged.
/// </summary>
internal static class RealtimeRegisterRecordMapper
{
    /// <summary>Reads one record of a zone.</summary>
    /// <param name="operation">The name of the operation, for the message of a failure.</param>
    /// <param name="wire">The record as the API answered it.</param>
    /// <returns>The record.</returns>
    /// <exception cref="RealtimeRegisterUnexpectedReplyException">
    /// The record has no name, type or content, which the API documents as required.
    /// </exception>
    public static RealtimeRegisterZoneRecord FromWire(string operation, RealtimeRegisterZoneRecordWire wire)
    {
        if (wire.Name is null || wire.Type is null || wire.Content is null)
        {
            throw new RealtimeRegisterUnexpectedReplyException(operation, "a record misses a required member");
        }

        return new RealtimeRegisterZoneRecord(wire.Name, wire.Type, wire.Content, wire.Ttl, wire.Prio);
    }

    /// <summary>Writes one record of a zone.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The record as the API takes it; a missing TTL or priority is left out.</returns>
    public static RealtimeRegisterZoneRecordWire ToWire(RealtimeRegisterZoneRecord record)
    {
        return new RealtimeRegisterZoneRecordWire(record.Name, record.Type, record.Content, record.Ttl, record.Prio);
    }
}
