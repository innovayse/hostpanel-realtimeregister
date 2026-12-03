using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Application;

/// <summary>
/// The promises of the SDK's registrar contract that a compiler cannot see, checked against the fake with the checks
/// the SDK ships for exactly this: repeats are safe, reads answer values, an unknown domain is not found.
/// </summary>
public sealed class RealtimeRegisterRegistrarContractTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>A registration repeated three times registers the domain once and keeps the reference.</summary>
    [Fact]
    public async Task RegisterAsync_Repeated_RegistersOnceAndKeepsTheReference()
    {
        var harness = new RealtimeRegisterHarness();

        var first = await RegistrarContract.AssertRegisterIsIdempotentAsync(
            harness.Plugin,
            harness.RegistrationOf(Name));

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(Name, first.Value?.RegistrarRef);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, "/v2/domains/example.com"));
    }

    /// <summary>A transfer repeated three times is ordered once and keeps the reference.</summary>
    [Fact]
    public async Task TransferAsync_Repeated_OrdersOnceAndKeepsTheReference()
    {
        var harness = new RealtimeRegisterHarness();
        var context = new RegistrarTransferContext(
            harness.Connection(),
            Name,
            harness.Server.TransferCode,
            false,
            FakeContacts.Host());

        var first = await RegistrarContract.AssertTransferIsIdempotentAsync(harness.Plugin, context);

        Assert.True(first.Value?.RequiresPolling);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, "/v2/domains/example.com/transfer"));
    }

    /// <summary>A renewal repeated three times renews once, through the expiry the host holds.</summary>
    [Fact]
    public async Task RenewAsync_Repeated_RenewsOnce()
    {
        var harness = new RealtimeRegisterHarness();
        var domain = harness.Hold(Name);
        var context = new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 1, domain.Expires);

        await RegistrarContract.AssertRenewIsIdempotentAsync(harness.Plugin, context);

        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, "/v2/domains/example.com/renew"));
    }

    /// <summary>Every change of the settings, repeated three times, is sent once.</summary>
    [Fact]
    public async Task TheSettings_Repeated_ChangeOnceEach()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name);
        var domain = harness.DomainOf(Name);
        var on = new RegistrarFlagContext(harness.Connection(), domain, true);
        var off = new RegistrarFlagContext(harness.Connection(), domain, false);

        await RegistrarContract.AssertSetNameserversIsIdempotentAsync(
            harness.Plugin,
            new RegistrarNameserversContext(harness.Connection(), domain, ["ns1.example.org", "ns2.example.org"]));
        await RegistrarContract.AssertSetAutoRenewIsIdempotentAsync(harness.Plugin, on);
        await RegistrarContract.AssertSetWhoisPrivacyIsIdempotentAsync(harness.Plugin, on);
        await RegistrarContract.AssertSetRegistrarLockIsIdempotentAsync(harness.Plugin, off);
        await RegistrarContract.AssertInitiateOutgoingTransferIsIdempotentAsync(
            harness.Plugin,
            harness.ContextOf(Name));

        Assert.Equal(4, harness.Server.Changes.Count);
    }

    /// <summary>A contact change repeated three times creates the contact and updates the domain once.</summary>
    [Fact]
    public async Task SetContactAsync_Repeated_ChangesOnce()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name);
        var context = new RegistrarContactContext(
            harness.Connection(),
            harness.DomainOf(Name),
            FakeContacts.Host("Max", "Mustermann", "max@example.test"));

        await RegistrarContract.AssertSetContactIsIdempotentAsync(harness.Plugin, context);

        Assert.Equal(2, harness.Server.Changes.Count);
    }

    /// <summary>Adding, updating and deleting a record, repeated three times each, write the zone once each.</summary>
    [Fact]
    public async Task TheDnsChanges_Repeated_WriteTheZoneOnceEach()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name);
        var domain = harness.DomainOf(Name);
        var added = new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "www", "192.0.2.1", 600, null);
        var updated = added with { Value = "192.0.2.2" };

        await RegistrarContract.AssertAddDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordContext(harness.Connection(), domain, added));
        await RegistrarContract.AssertUpdateDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordUpdateContext(harness.Connection(), domain, added, updated));
        await RegistrarContract.AssertDeleteDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordRemovalContext(harness.Connection(), domain, updated));

        Assert.Equal(3, harness.Server.Changes.Count);
        Assert.Empty(harness.Server.DomainOf(Name).Zone ?? []);
    }

    /// <summary>Every read of a held domain answers a value.</summary>
    [Fact]
    public async Task TheReads_OfAHeldDomain_AnswerValues()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name, domain => domain.Zone = [new FakeRecord(Name, "A", "192.0.2.1", 600)]);

        await RegistrarContract.AssertReadsAnswerValuesAsync(harness.Plugin, harness.ContextOf(Name));
    }

    /// <summary>Every operation on a domain the account does not hold is not found, never an exception.</summary>
    [Fact]
    public async Task TheOperations_OnAnUnknownDomain_AreNotFound()
    {
        var harness = new RealtimeRegisterHarness();

        await RegistrarContract.AssertUnknownDomainIsNotFoundAsync(
            harness.Plugin,
            harness.ContextOf("unknown.example.test"));
    }

    /// <summary>The price list is not supported, and nothing is sent.</summary>
    [Fact]
    public async Task GetTldPricingAsync_AnyAccount_IsNotSupportedAndSendsNothing()
    {
        var harness = new RealtimeRegisterHarness();

        var result = await harness.Plugin.GetTldPricingAsync(
            new RegistrarPricingContext(harness.Connection()),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>The connection test answers instead of throwing, for a good key and for a wrong one.</summary>
    [Fact]
    public async Task TestConnectionAsync_GoodAndWrongKey_AnswersInsteadOfThrowing()
    {
        var harness = new RealtimeRegisterHarness();

        var good = await RegistrarContract.AssertTestConnectionAnswersAsync(
            harness.Plugin,
            new RegistrarTestConnectionContext(harness.Connection()));
        var refused = await RegistrarContract.AssertTestConnectionAnswersAsync(
            harness.Plugin,
            new RegistrarTestConnectionContext(harness.Connection() with { ApiKey = "d3Jvbmc=" }));

        Assert.Equal(PanelConnectionOutcome.Connected, good.Outcome);
        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, refused.Outcome);
    }
}
