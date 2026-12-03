namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;

/// <summary>
/// The members of a zone the plugin reads: its own records. The records of a template are not editable.
/// </summary>
/// <param name="Records">The records of the zone, or null when it has none.</param>
internal sealed record RealtimeRegisterZoneWire(IReadOnlyList<RealtimeRegisterZoneRecordWire?>? Records);
