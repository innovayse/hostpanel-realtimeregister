using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Domain;

/// <summary>The DNS rules: the mapping of names and types, sameness, and edits that keep the other records.</summary>
public sealed class RealtimeRegisterDnsRecordsTests
{
    /// <summary>The domain of the zone.</summary>
    private static readonly RealtimeRegisterDomainName Domain = new("example.com");

    /// <summary>
    /// Full names map to relative ones and back; a name outside the zone and an unknown type are skipped.
    /// </summary>
    [Fact]
    public void ToRegistrarAndBack_Names_AreRelativeToTheZone()
    {
        var apex = new RealtimeRegisterZoneRecord("example.com", "A", "192.0.2.1", null, null);
        var www = new RealtimeRegisterZoneRecord("WWW.example.com.", "CNAME", "example.com", 300, null);
        var outside = new RealtimeRegisterZoneRecord("example.net", "A", "192.0.2.1", null, null);
        var unknown = new RealtimeRegisterZoneRecord("example.com", "HINFO", "x y", null, null);

        Assert.Equal("@", RealtimeRegisterDnsRecords.ToRegistrar(apex, Domain)?.Host);
        Assert.Equal(0, RealtimeRegisterDnsRecords.ToRegistrar(apex, Domain)?.Ttl);
        Assert.Equal("www", RealtimeRegisterDnsRecords.ToRegistrar(www, Domain)?.Host);
        Assert.Null(RealtimeRegisterDnsRecords.ToRegistrar(outside, Domain));
        Assert.Null(RealtimeRegisterDnsRecords.ToRegistrar(unknown, Domain));
        var back = RealtimeRegisterDnsRecords.ToZone(
            new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "@", "192.0.2.1", 0, null),
            Domain);
        Assert.Equal(apex, back);
    }

    /// <summary>A priority is kept for MX and SRV only, and both need one to be sent.</summary>
    [Fact]
    public void IsAcceptable_Priorities_AreRequiredForMxAndSrvOnly()
    {
        var mx = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mx.example.net", 300, null);
        var txt = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Txt, "@", "v=spf1 -all", 300, 5);

        Assert.False(RealtimeRegisterDnsRecords.IsAcceptable(mx));
        Assert.True(RealtimeRegisterDnsRecords.IsAcceptable(mx with { Priority = 10 }));
        Assert.True(RealtimeRegisterDnsRecords.IsAcceptable(txt));
        Assert.Null(RealtimeRegisterDnsRecords.ToZone(txt, Domain).Prio);
    }

    /// <summary>A text value is compared exactly; other values ignore case and a trailing dot.</summary>
    [Fact]
    public void Same_Values_CompareByType()
    {
        var cname = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Cname, "www", "Example.com.", 0, null);
        var txt = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Txt, "@", "Hello", 0, null);

        Assert.True(RealtimeRegisterDnsRecords.Same(cname, cname with { Value = "example.com" }));
        Assert.False(RealtimeRegisterDnsRecords.Same(txt, txt with { Value = "hello" }));
    }

    /// <summary>Replacing a record keeps its place and every other record, the unknown types included.</summary>
    [Fact]
    public void Replaced_OneRecord_KeepsThePlaceAndTheOthers()
    {
        var zone = new List<RealtimeRegisterZoneRecord>
        {
            new("example.com", "A", "192.0.2.1", 300, null),
            new("go.example.com", "URL", "https://example.net/", null, null),
        };
        var current = new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "@", "192.0.2.1", 300, null);

        var result = RealtimeRegisterDnsRecords.Replaced(zone, Domain, current, current with { Value = "192.0.2.2" });

        Assert.Equal("192.0.2.2", result[0].Content);
        Assert.Equal(zone[1], result[1]);
    }
}
