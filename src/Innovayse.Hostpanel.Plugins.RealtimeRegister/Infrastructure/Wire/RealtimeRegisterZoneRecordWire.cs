namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>One record of a zone, as the API reads and writes it.</summary>
/// <param name="Name">The full record name.</param>
/// <param name="Type">The record type word.</param>
/// <param name="Content">The type specific content.</param>
/// <param name="Ttl">The time to live in seconds, or null for the default of the zone.</param>
/// <param name="Prio">The priority, or null.</param>
internal sealed record RealtimeRegisterZoneRecordWire(string? Name, string? Type, string? Content, int? Ttl, int? Prio);
