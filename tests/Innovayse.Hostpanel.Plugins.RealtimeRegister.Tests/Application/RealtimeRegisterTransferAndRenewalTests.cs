using System.Globalization;
using System.Text.Json.Nodes;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Application;

/// <summary>
/// The incoming transfer, its check and its cancel, and the renewal: what is sent, what a vendor refusal becomes, and
/// that a retry after a lost answer never transfers or renews twice.
/// </summary>
public sealed class RealtimeRegisterTransferAndRenewalTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>The path of the transfer of the domain.</summary>
    private const string TransferPath = "/v2/domains/example.com/transfer";

    /// <summary>The path of the renewal of the domain.</summary>
    private const string RenewPath = "/v2/domains/example.com/renew";

    /// <summary>Builds a transfer of the domain.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="code">The authorization code.</param>
    /// <returns>The context.</returns>
    private static RegistrarTransferContext TransferOf(RealtimeRegisterHarness harness, string code)
    {
        return new RegistrarTransferContext(harness.Connection(), Name, code, false, FakeContacts.Host());
    }

    /// <summary>A new transfer sends the code once and answers an order to poll.</summary>
    [Fact]
    public async Task TransferAsync_NewTransfer_SendsTheCodeAndAnswersAnOrderToPoll()
    {
        var harness = new RealtimeRegisterHarness();

        var result = await harness.Plugin.TransferAsync(
            TransferOf(harness, harness.Server.TransferCode),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.True(result.Value?.RequiresPolling);
        var body = JsonNode.Parse(Assert.Single(harness.Server.Changes, request => request.Path == TransferPath).Body);
        Assert.Equal(harness.Server.TransferCode, body?["authcode"]?.GetValue<string>());
        Assert.Equal(12, body?["period"]?.GetValue<int>());
    }

    /// <summary>A transfer the vendor already runs is answered as applied and not ordered again.</summary>
    [Fact]
    public async Task TransferAsync_TransferUnderWay_AnswersAlreadyAppliedWithoutOrdering()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.AddTransfer(Name, new FakeTransfer { ProcessId = 42 });

        var result = await harness.Plugin.TransferAsync(
            TransferOf(harness, harness.Server.TransferCode),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Empty(harness.Server.Changes);
    }

    /// <summary>
    /// The answer of a transfer is lost: the retry finds the running transfer and does not order a second one.
    /// </summary>
    [Fact]
    public async Task TransferAsync_AnswerLost_RetryDoesNotTransferTwice()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.LoseAnswerWhen = request => request.Method == HttpMethod.Post && request.Path == TransferPath;
        var context = TransferOf(harness, harness.Server.TransferCode);

        await Assert.ThrowsAsync<RealtimeRegisterUnavailableException>(
            () => harness.Plugin.TransferAsync(context, CancellationToken.None));
        harness.Server.LoseAnswerWhen = null;
        var retry = await harness.Plugin.TransferAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, TransferPath));
    }

    /// <summary>A code the vendor refuses with <c>AuthCodeInvalidError</c> is refused as an invalid code.</summary>
    [Fact]
    public async Task TransferAsync_WrongCode_RefusesWithEppCodeInvalid()
    {
        var harness = new RealtimeRegisterHarness();

        var result = await harness.Plugin.TransferAsync(TransferOf(harness, "Wrong-Code"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.EppCodeInvalid, result.Reason);
    }

    /// <summary>A code longer than the 64 characters the vendor allows is refused before anything is sent.</summary>
    [Fact]
    public async Task TransferAsync_CodeTooLong_RefusesAndSendsNothing()
    {
        var harness = new RealtimeRegisterHarness();

        var result = await harness.Plugin.TransferAsync(
            TransferOf(harness, new string('x', RealtimeRegisterLimits.MaxAuthCodeLength + 1)),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.EppCodeInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A running incoming transfer keeps the host polling; one that was rejected is refused.</summary>
    [Fact]
    public async Task CheckDomainActiveAsync_TransferRunningThenRejected_PollsThenRefuses()
    {
        var harness = new RealtimeRegisterHarness();
        var transfer = new FakeTransfer { ProcessId = 42 };
        harness.Server.AddTransfer(Name, transfer);

        var running = await harness.Plugin.CheckDomainActiveAsync(harness.ContextOf(Name), CancellationToken.None);
        transfer.Status = "rejected";
        var rejected = await harness.Plugin.CheckDomainActiveAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.True(running.Value?.RequiresPolling);
        Assert.Equal(RegistrarRefusalReason.TransferNotAllowed, rejected.Reason);
    }

    /// <summary>
    /// A running incoming transfer is cancelled through its process, and a second cancel is applied already.
    /// </summary>
    [Fact]
    public async Task CancelTransferAsync_Running_CancelsTheProcessOnce()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.AddTransfer(Name, new FakeTransfer { ProcessId = 42 });

        var first = await harness.Plugin.CancelTransferAsync(harness.ContextOf(Name), CancellationToken.None);
        var second = await harness.Plugin.CancelTransferAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Delete, "/v2/processes/42"));
    }

    /// <summary>
    /// A renewal sends the period in months and the expiry it read, which the vendor documents as the guard against a
    /// repeated renewal, and answers the new expiry.
    /// </summary>
    [Fact]
    public async Task RenewAsync_HeldDomain_SendsTheExpiryGuardAndAnswersTheNewExpiry()
    {
        var harness = new RealtimeRegisterHarness();
        var domain = harness.Hold(Name);
        var held = domain.Expires;

        var result = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 2, held),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(held.AddYears(2), result.Value?.ExpiresAt);
        var body = JsonNode.Parse(Assert.Single(harness.Server.Changes).Body);
        Assert.Equal(24, body?["period"]?.GetValue<int>());
        var guard = body?["expiryDate"]?.GetValue<string>() ?? string.Empty;
        Assert.Equal(held, DateTimeOffset.Parse(guard, CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// The answer of a renewal is lost: the retry sees the new expiry and does not renew a second time.
    /// </summary>
    [Fact]
    public async Task RenewAsync_AnswerLost_RetryDoesNotRenewTwice()
    {
        var harness = new RealtimeRegisterHarness();
        var domain = harness.Hold(Name);
        var context = new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 1, domain.Expires);
        harness.Server.LoseAnswerWhen = request => request.Path == RenewPath;

        await Assert.ThrowsAsync<RealtimeRegisterUnavailableException>(
            () => harness.Plugin.RenewAsync(context, CancellationToken.None));
        harness.Server.LoseAnswerWhen = null;
        var retry = await harness.Plugin.RenewAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, RenewPath));
        Assert.Equal(new DateTimeOffset(2028, 1, 1, 0, 0, 0, TimeSpan.Zero), domain.Expires);
    }

    /// <summary>A domain the account does not hold is not found, and nothing is renewed.</summary>
    [Fact]
    public async Task RenewAsync_UnknownDomain_IsNotFound()
    {
        var harness = new RealtimeRegisterHarness();

        var result = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 1, null),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
        Assert.Empty(harness.Server.Changes);
    }
}
