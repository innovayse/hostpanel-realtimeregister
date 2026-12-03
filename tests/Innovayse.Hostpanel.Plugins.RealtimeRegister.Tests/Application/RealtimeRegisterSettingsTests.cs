using System.Text.Json.Nodes;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Application;

/// <summary>
/// The settings of a held domain: nameservers, the lock, the switches, the authorization code and the contacts. Every
/// change is one domain update, and a state that is already as wanted sends nothing.
/// </summary>
public sealed class RealtimeRegisterSettingsTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>Reads the body of the one domain update that was sent.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The body.</returns>
    private static JsonNode? UpdateBody(RealtimeRegisterHarness harness)
    {
        var update = Assert.Single(harness.Server.Changes);
        Assert.Equal("/v2/domains/example.com/update", update.Path);
        return JsonNode.Parse(update.Body);
    }

    /// <summary>New nameservers are sent as the complete list in a domain update.</summary>
    [Fact]
    public async Task SetNameserversAsync_NewServers_SendsTheCompleteList()
    {
        var harness = new RealtimeRegisterHarness();
        var domain = harness.Hold(Name);

        var result = await harness.Plugin.SetNameserversAsync(
            new RegistrarNameserversContext(harness.Connection(), harness.DomainOf(Name), ["NS1.Example.org."]),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(new[] { "ns1.example.org" }, domain.Nameservers);
        Assert.Null(UpdateBody(harness)?["status"]);
    }

    /// <summary>
    /// The nameservers the domain already has, in another order, are applied already and nothing is sent.
    /// </summary>
    [Fact]
    public async Task SetNameserversAsync_SameServers_AnswersAlreadyAppliedWithoutAnUpdate()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.SetNameserversAsync(
            new RegistrarNameserversContext(
                harness.Connection(),
                harness.DomainOf(Name),
                ["ns2.example.net", "ns1.example.net"]),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Empty(harness.Server.Changes);
    }

    /// <summary>More than the ten nameservers the vendor allows are refused before anything is sent.</summary>
    [Fact]
    public async Task SetNameserversAsync_ElevenServers_RefusesAndSendsNothing()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name);
        var servers = Enumerable.Range(1, 11).Select(index => "ns" + index + ".example.net").ToList();

        var result = await harness.Plugin.SetNameserversAsync(
            new RegistrarNameserversContext(harness.Connection(), harness.DomainOf(Name), servers),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.NameserverInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// Removing the lock sends the status list without the transfer prohibition and keeps every other status word,
    /// because the vendor lets only the client statuses change.
    /// </summary>
    [Fact]
    public async Task SetRegistrarLockAsync_Unlock_KeepsTheOtherStatusWords()
    {
        var harness = new RealtimeRegisterHarness();
        var domain = harness.Hold(Name, held => held.Statuses = ["OK", "CLIENT_TRANSFER_PROHIBITED", "SERVER_HOLD"]);

        var result = await harness.Plugin.SetRegistrarLockAsync(
            new RegistrarFlagContext(harness.Connection(), harness.DomainOf(Name), false),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(new[] { "OK", "SERVER_HOLD" }, domain.Statuses);
    }

    /// <summary>Setting the lock on a locked domain is applied already and nothing is sent.</summary>
    [Fact]
    public async Task SetRegistrarLockAsync_AlreadyLocked_AnswersAlreadyApplied()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.SetRegistrarLockAsync(
            new RegistrarFlagContext(harness.Connection(), harness.DomainOf(Name), true),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Empty(harness.Server.Changes);
    }

    /// <summary>Preparing an outgoing transfer removes the lock.</summary>
    [Fact]
    public async Task InitiateOutgoingTransferAsync_LockedDomain_RemovesTheLock()
    {
        var harness = new RealtimeRegisterHarness();
        var domain = harness.Hold(Name);

        await harness.Plugin.InitiateOutgoingTransferAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.DoesNotContain("CLIENT_TRANSFER_PROHIBITED", domain.Statuses);
    }

    /// <summary>The automatic renewal and privacy switches are sent each in their own member of the update.</summary>
    [Fact]
    public async Task TheSwitches_Changed_SendTheirMember()
    {
        var harness = new RealtimeRegisterHarness();
        var domain = harness.Hold(Name);
        var on = new RegistrarFlagContext(harness.Connection(), harness.DomainOf(Name), true);

        await harness.Plugin.SetAutoRenewAsync(on, CancellationToken.None);
        await harness.Plugin.SetWhoisPrivacyAsync(on, CancellationToken.None);

        Assert.True(domain.AutoRenew);
        Assert.True(domain.Privacy);
        Assert.Equal(2, harness.Server.Changes.Count);
    }

    /// <summary>The authorization code is read from the domain details.</summary>
    [Fact]
    public async Task GetEppCodeAsync_HeldDomain_AnswersTheCode()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.GetEppCodeAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal("Fake-Code-7", result.Value?.Code);
    }

    /// <summary>Details without a code are refused, and nothing is changed to make one.</summary>
    [Fact]
    public async Task GetEppCodeAsync_NoCode_RefusesWithoutChangingTheDomain()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name, held => held.AuthCode = null);

        var result = await harness.Plugin.GetEppCodeAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.TransferNotAllowed, result.Reason);
        Assert.Empty(harness.Server.Changes);
    }

    /// <summary>The registrant is read through the handle the domain names, and its one name is split in two.</summary>
    [Fact]
    public async Task GetContactAsync_HeldDomain_AnswersTheRegistrant()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.GetContactAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal("Jane", result.Value?.FirstName);
        Assert.Equal("Doe", result.Value?.LastName);
        Assert.Equal("+1.5550100", result.Value?.Phone);
        Assert.Equal("US", result.Value?.Country);
    }

    /// <summary>
    /// A new contact is created once and the domain is pointed at it in every role; repeating the change sends nothing.
    /// </summary>
    [Fact]
    public async Task SetContactAsync_NewContact_CreatesItAndPointsEveryRoleAtIt()
    {
        var harness = new RealtimeRegisterHarness();
        var domain = harness.Hold(Name);
        var context = new RegistrarContactContext(
            harness.Connection(),
            harness.DomainOf(Name),
            FakeContacts.Host("Max", "Mustermann", "max@example.test"));

        var first = await harness.Plugin.SetContactAsync(context, CancellationToken.None);
        var second = await harness.Plugin.SetContactAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(2, harness.Server.Changes.Count);
        Assert.All(domain.Contacts.Values, handle => Assert.Equal(domain.Registrant, handle));
        Assert.Equal("Max Mustermann", harness.Server.Contacts[domain.Registrant]["name"]?.GetValue<string>());
    }
}
