namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>The body of a zone update: the complete record list the zone should have.</summary>
/// <param name="Records">The records.</param>
internal sealed record RealtimeRegisterZoneUpdateWire(IReadOnlyList<RealtimeRegisterZoneRecordWire> Records);
