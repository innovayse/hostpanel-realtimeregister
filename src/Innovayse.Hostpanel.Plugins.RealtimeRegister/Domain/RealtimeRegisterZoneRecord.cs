namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>
/// One record of a DNS zone exactly as the API keeps it. Records of a type the host cannot represent are kept in this
/// form too, so writing the zone back never drops them.
/// </summary>
/// <param name="Name">The full record name, such as <c>www.example.com</c>, as the API writes it.</param>
/// <param name="Type">The record type word, such as <c>A</c> or <c>MX</c>.</param>
/// <param name="Content">The type specific content, without the priority.</param>
/// <param name="Ttl">The time to live in seconds, or null for the default of the zone.</param>
/// <param name="Prio">The priority of an MX, SRV, URI, SVCB or HTTPS record, otherwise null.</param>
internal sealed record RealtimeRegisterZoneRecord(string Name, string Type, string Content, int? Ttl, int? Prio);
