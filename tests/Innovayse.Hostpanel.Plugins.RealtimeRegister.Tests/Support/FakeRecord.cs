namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

/// <summary>One record of a zone of the fake, in the shape the API documents.</summary>
/// <param name="Name">The full record name.</param>
/// <param name="Type">The record type word.</param>
/// <param name="Content">The content.</param>
/// <param name="Ttl">The time to live, or null.</param>
/// <param name="Prio">The priority, or null.</param>
internal sealed record FakeRecord(string Name, string Type, string Content, int? Ttl, int? Prio = null);
