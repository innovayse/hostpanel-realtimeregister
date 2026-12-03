using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Application;

/// <summary>
/// The DNS records of a zone the vendor hosts: the vendor updates a zone by its whole record list, so every change must
/// keep the records it does not touch, those of types the host cannot show included.
/// </summary>
public sealed class RealtimeRegisterDnsTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>A record of a type the host cannot represent, which must survive every change.</summary>
    private static readonly FakeRecord Forward = new("go.example.com", "URL", "https://example.net/", 3600);

    /// <summary>Puts a domain with a zone of three records in the account.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The domain.</returns>
    private static FakeDomain HoldZone(RealtimeRegisterHarness harness)
    {
        return harness.Hold(Name, domain => domain.Zone =
        [
            new FakeRecord("example.com", "A", "192.0.2.1", 3600),
            new FakeRecord("example.com", "MX", "mail.example.com", 3600, 10),
            Forward,
        ]);
    }

    /// <summary>
    /// The records are read with names relative to the zone, and a type the host cannot show is left out.
    /// </summary>
    [Fact]
    public async Task GetDnsRecordsAsync_Zone_AnswersTheRecordsTheHostCanShow()
    {
        var harness = new RealtimeRegisterHarness();
        HoldZone(harness);

        var result = await harness.Plugin.GetDnsRecordsAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(
            new[]
            {
                new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "@", "192.0.2.1", 3600, null),
                new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail.example.com", 3600, 10),
            },
            result.Value);
    }

    /// <summary>A domain without a zone here is not found.</summary>
    [Fact]
    public async Task GetDnsRecordsAsync_NoZone_IsNotFound()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name, domain => domain.Zone = null);

        var result = await harness.Plugin.GetDnsRecordsAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
    }

    /// <summary>A new record is added with its full name, and the record of the unknown type is kept.</summary>
    [Fact]
    public async Task AddDnsRecordAsync_NewRecord_KeepsEveryOtherRecord()
    {
        var harness = new RealtimeRegisterHarness();
        var domain = HoldZone(harness);
        var record = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Txt, "www", "hello", 300, null);

        var result = await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(harness.Connection(), harness.DomainOf(Name), record),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(4, domain.Zone?.Count);
        Assert.Contains(Forward, domain.Zone ?? []);
        Assert.Contains(new FakeRecord("www.example.com", "TXT", "hello", 300), domain.Zone ?? []);
    }

    /// <summary>A record the zone already holds is applied already and the zone is not written.</summary>
    [Fact]
    public async Task AddDnsRecordAsync_RecordAlreadyThere_AnswersAlreadyApplied()
    {
        var harness = new RealtimeRegisterHarness();
        HoldZone(harness);
        var record = new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "@", "192.0.2.1", 0, null);

        var result = await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(harness.Connection(), harness.DomainOf(Name), record),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Empty(harness.Server.Changes);
    }

    /// <summary>
    /// An MX record without a priority, which the vendor requires, is refused before anything is sent.
    /// </summary>
    [Fact]
    public async Task AddDnsRecordAsync_MxWithoutPriority_RefusesAndSendsNothing()
    {
        var harness = new RealtimeRegisterHarness();
        HoldZone(harness);
        var record = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mx.example.net", 300, null);

        var result = await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(harness.Connection(), harness.DomainOf(Name), record),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.DnsRecordInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A record is changed in its place, and a repeat finds the change done.</summary>
    [Fact]
    public async Task UpdateDnsRecordAsync_HeldRecord_ChangesItOnce()
    {
        var harness = new RealtimeRegisterHarness();
        var domain = HoldZone(harness);
        var current = new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "@", "192.0.2.1", 3600, null);
        var context = new RegistrarDnsRecordUpdateContext(
            harness.Connection(),
            harness.DomainOf(Name),
            current,
            current with { Value = "192.0.2.9" });

        var first = await harness.Plugin.UpdateDnsRecordAsync(context, CancellationToken.None);
        var second = await harness.Plugin.UpdateDnsRecordAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(new FakeRecord("example.com", "A", "192.0.2.9", 3600), domain.Zone?[0]);
        Assert.Single(harness.Server.Changes);
    }

    /// <summary>A record is removed and the others stay; removing it again is applied already.</summary>
    [Fact]
    public async Task DeleteDnsRecordAsync_HeldRecord_RemovesOnlyIt()
    {
        var harness = new RealtimeRegisterHarness();
        var domain = HoldZone(harness);
        var record = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail.example.com.", 0, 10);
        var context = new RegistrarDnsRecordRemovalContext(harness.Connection(), harness.DomainOf(Name), record);

        var first = await harness.Plugin.DeleteDnsRecordAsync(context, CancellationToken.None);
        var second = await harness.Plugin.DeleteDnsRecordAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(2, domain.Zone?.Count);
        Assert.Contains(Forward, domain.Zone ?? []);
    }
}
