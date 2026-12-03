namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

/// <summary>A domain the fake Realtime Register holds for the customer. Every member is made up.</summary>
internal sealed class FakeDomain
{
    /// <summary>Gets or sets the handle of the registrant.</summary>
    public string Registrant { get; set; } = "registrant-1";

    /// <summary>Gets the handles of the contacts of the other roles, by role word.</summary>
    public Dictionary<string, string> Contacts { get; } = new(StringComparer.Ordinal)
    {
        ["ADMIN"] = "registrant-1",
        ["BILLING"] = "registrant-1",
        ["TECH"] = "registrant-1",
    };

    /// <summary>Gets or sets the nameservers.</summary>
    public List<string> Nameservers { get; set; } = ["ns1.example.net", "ns2.example.net"];

    /// <summary>Gets or sets the status words.</summary>
    public List<string> Statuses { get; set; } = ["OK", "CLIENT_TRANSFER_PROHIBITED"];

    /// <summary>Gets or sets a value indicating whether the domain renews by itself.</summary>
    public bool AutoRenew { get; set; }

    /// <summary>Gets or sets a value indicating whether privacy protection is on.</summary>
    public bool Privacy { get; set; }

    /// <summary>Gets or sets the authorization code, or null when the details carry none.</summary>
    public string? AuthCode { get; set; } = "Fake-Code-7";

    /// <summary>Gets or sets when the registration ends.</summary>
    public DateTimeOffset Expires { get; set; } = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Gets or sets the records of the zone, or null when the domain has no zone here.</summary>
    public List<FakeRecord>? Zone { get; set; } = [];
}
