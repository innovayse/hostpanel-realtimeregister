using System.Net;
using System.Text.Json.Nodes;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Application;

/// <summary>
/// The availability check and the registration: what is sent, what a vendor refusal becomes, and the promise that a
/// retry after a lost answer or a timeout never buys the domain twice and never reports a domain it did not get.
/// </summary>
public sealed class RealtimeRegisterRegistrationTests
{
    /// <summary>The domain the tests register.</summary>
    private const string Name = "example.com";

    /// <summary>The path that registers the domain.</summary>
    private const string RegisterPath = "/v2/domains/example.com";

    /// <summary>An available name is answered available, from the documented check.</summary>
    [Fact]
    public async Task CheckAvailabilityAsync_FreeName_AnswersAvailable()
    {
        var harness = new RealtimeRegisterHarness();

        var result = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection(), Name),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.True(result.Value?.IsAvailable);
        Assert.Equal(
            "/v2/domains/example.com/check?renewPrice=true",
            Assert.Single(harness.Server.Requests).PathAndQuery);
    }

    /// <summary>An available premium name carries its prices, converted exactly from cents.</summary>
    [Fact]
    public async Task CheckAvailabilityAsync_PremiumName_AnswersThePricesFromCents()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.Interceptor = _ => FakeRealtimeRegisterServer.Json(
            HttpStatusCode.OK,
            new JsonObject
            {
                ["available"] = true,
                ["premium"] = true,
                ["currency"] = "EUR",
                ["price"] = 125050,
                ["renewPrice"] = 4999,
            });

        var result = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection(), Name),
            CancellationToken.None);

        Assert.Equal(RegistrarAvailabilityReason.Premium, result.Value?.Reason);
        Assert.Equal(new RegistrarPremiumPrice("EUR", 1250.50m, 49.99m), result.Value?.PremiumPrice);
    }

    /// <summary>A top level domain the vendor refuses with <c>UnsupportedTld</c> is refused as not supported.</summary>
    [Fact]
    public async Task CheckAvailabilityAsync_UnsupportedTld_RefusesWithTldNotSupported()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.UnsupportedTlds.Add("test");

        var result = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection(), "example.test"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.TldNotSupported, result.Reason);
    }

    /// <summary>
    /// A registration reads the domain, creates the contact once (one contact serves every role), and registers with
    /// the
    /// customer, the registrant, the period in months, the nameservers and the three role contacts.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_NewName_CreatesTheContactAndRegisters()
    {
        var harness = new RealtimeRegisterHarness();

        var result = await harness.Plugin.RegisterAsync(harness.RegistrationOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(Name, result.Value?.RegistrarRef);
        Assert.False(result.Value?.RequiresPolling);
        Assert.Equal(new DateTimeOffset(2027, 11, 12, 10, 0, 0, TimeSpan.Zero), result.Value?.ExpiresAt);
        var created = Assert.Single(harness.Server.Changes, request => request.Path.Contains("/contacts/"));
        var handle = created.Path.Split('/')[^1];
        Assert.StartsWith(RealtimeRegisterContact.HandlePrefix, handle, StringComparison.Ordinal);
        var body = JsonNode.Parse(Assert.Single(harness.Server.Changes, request => request.Path == RegisterPath).Body);
        Assert.Equal(RealtimeRegisterHarness.Customer, body?["customer"]?.GetValue<string>());
        Assert.Equal(handle, body?["registrant"]?.GetValue<string>());
        Assert.Equal(12, body?["period"]?.GetValue<int>());
        Assert.Equal(2, body?["ns"]?.AsArray().Count);
        Assert.Equal(3, body?["contacts"]?.AsArray().Count);
    }

    /// <summary>A registration the vendor accepts with 202 answers an order that the host polls.</summary>
    [Fact]
    public async Task RegisterAsync_VendorAccepts_AnswersAnOrderToPoll()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.RegistrationRunsOn = true;

        var result = await harness.Plugin.RegisterAsync(harness.RegistrationOf(Name), CancellationToken.None);
        var later = await harness.Plugin.CheckDomainActiveAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.True(result.Value?.RequiresPolling);
        Assert.True(later.Value?.RequiresPolling);
    }

    /// <summary>A name the account already holds is answered as applied and nothing is ordered or created.</summary>
    [Fact]
    public async Task RegisterAsync_NameAlreadyHeld_AnswersAlreadyAppliedWithoutOrdering()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.RegisterAsync(harness.RegistrationOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(Name, result.Value?.RegistrarRef);
        Assert.Empty(harness.Server.Changes);
    }

    /// <summary>
    /// The vendor registers the domain and the answer is lost: the call throws, so the order stays pending; the retry
    /// finds the domain and answers it as applied, and the domain is registered once.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_AnswerLost_RetryFindsTheDomainAndDoesNotRegisterTwice()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.LoseAnswerWhen = request => request.Method == HttpMethod.Post && request.Path == RegisterPath;

        var thrown = await Assert.ThrowsAsync<RealtimeRegisterUnavailableException>(
            () => harness.Plugin.RegisterAsync(harness.RegistrationOf(Name), CancellationToken.None));
        harness.Server.LoseAnswerWhen = null;
        var retry = await harness.Plugin.RegisterAsync(harness.RegistrationOf(Name), CancellationToken.None);

        Assert.Equal(RealtimeRegisterUnavailableKind.ServerError, thrown.Kind);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, RegisterPath));
    }

    /// <summary>
    /// The vendor does not answer the registration in time: the call throws a timeout and never reports the domain as
    /// registered.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_VendorTimesOut_ThrowsAndReportsNothing()
    {
        var harness = new RealtimeRegisterHarness();
        var stalling = new StallingStream();
        harness.Server.Interceptor = request => request.Method == HttpMethod.Post && request.Path == RegisterPath
            ? new HttpResponseMessage(HttpStatusCode.Created) { Content = new StreamContent(stalling) }
            : null;

        var pending = harness.Plugin.RegisterAsync(harness.RegistrationOf(Name), CancellationToken.None);
        await stalling.ReadEntered;
        harness.Time.Advance(RealtimeRegisterHarness.Deadline);
        var thrown = await Assert.ThrowsAsync<RealtimeRegisterUnavailableException>(() => pending);

        Assert.Equal(RealtimeRegisterUnavailableKind.Timeout, thrown.Kind);
    }

    /// <summary>
    /// The vendor refuses for lack of credit (<c>InsufficientCreditException</c>): the plugin refuses with insufficient
    /// funds, and the log names the operation, the status and the type, never the message of the vendor.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_VendorOutOfCredit_RefusesWithInsufficientFunds()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.OutOfCredit = true;

        var result = await harness.Plugin.RegisterAsync(harness.RegistrationOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.InsufficientFunds, result.Reason);
        var line = Assert.Single(harness.Logger.Entries).Message;
        Assert.Contains("Register", line, StringComparison.Ordinal);
        Assert.Contains("400", line, StringComparison.Ordinal);
        Assert.Contains("InsufficientCreditException", line, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeRealtimeRegisterServer.MessageMarker, line, StringComparison.Ordinal);
    }

    /// <summary>A name registered elsewhere is refused as unavailable.</summary>
    [Fact]
    public async Task RegisterAsync_NameTakenElsewhere_RefusesAsUnavailable()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.TakenNames.Add(Name);

        var result = await harness.Plugin.RegisterAsync(harness.RegistrationOf(Name), CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.DomainUnavailable, result.Reason);
    }

    /// <summary>A phone without the dot after the country calling code is refused before anything is sent.</summary>
    [Fact]
    public async Task RegisterAsync_PhoneNotInTheVendorFormat_RefusesAndSendsNothing()
    {
        var harness = new RealtimeRegisterHarness();
        var context = harness.RegistrationOf(Name) with { Contact = FakeContacts.Host() with { Phone = "+15550100" } };

        var result = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>Registry attributes the plugin cannot send refuse the order before anything is sent.</summary>
    [Fact]
    public async Task RegisterAsync_ExtendedAttributes_RefusesAsNotSupportedAndSendsNothing()
    {
        var harness = new RealtimeRegisterHarness();
        var context = harness.RegistrationOf(Name) with
        {
            ExtendedAttributes = new Dictionary<string, string> { ["company-number"] = "12345" },
        };

        var result = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.TldNotSupported, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A connection without a key is refused as access denied and nothing is sent.</summary>
    [Fact]
    public async Task RegisterAsync_NoKey_RefusesAsAccessDeniedAndSendsNothing()
    {
        var harness = new RealtimeRegisterHarness();
        var context = harness.RegistrationOf(Name) with { Connection = harness.Connection() with { ApiKey = null } };

        var result = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.AccessDenied, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// The vendor creates the contact and the answer is lost: the call throws before any domain is ordered, and the
    /// retry meets the same handle (<c>ObjectExists</c>), goes on, and the contact is kept once and the domain
    /// registered once.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_ContactAnswerLost_RetryReusesTheContactAndRegistersOnce()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.LoseAnswerWhen = request =>
            request.Method == HttpMethod.Post && request.Path.Contains("/contacts/");

        await Assert.ThrowsAsync<RealtimeRegisterUnavailableException>(
            () => harness.Plugin.RegisterAsync(harness.RegistrationOf(Name), CancellationToken.None));
        harness.Server.LoseAnswerWhen = null;
        var retry = await harness.Plugin.RegisterAsync(harness.RegistrationOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, retry.Outcome);
        Assert.Single(harness.Server.Contacts.Keys, handle => handle != RealtimeRegisterHarness.RegistrantHandle);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, RegisterPath));
    }

    /// <summary>
    /// A phone the host sent in parts reaches the vendor as <c>+CC.NNNN</c> in the <c>voice</c> member of the contact,
    /// even when its text has no dot.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_StructuredPhone_SendsTheVoiceInTheVendorFormat()
    {
        var harness = new RealtimeRegisterHarness();
        var context = harness.RegistrationOf(Name) with
        {
            Contact = FakeContacts.Host() with
            {
                Phone = "+374 10 123456",
                PhoneNumber = RegistrarPhone.Create(374, "10123456"),
            },
        };

        var result = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var contact = Assert.Single(
            harness.Server.Contacts,
            held => held.Key != RealtimeRegisterHarness.RegistrantHandle).Value;
        Assert.Equal("+374.10123456", contact["voice"]?.GetValue<string>());
    }
}
