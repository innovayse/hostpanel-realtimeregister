using System.Net;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Application;

/// <summary>
/// The key, the authorization code and the contact never reach an address, a log line, an exception message or a
/// printed record, and the message text of the vendor never leaves the plugin.
/// </summary>
public sealed class RealtimeRegisterSecretHandlingTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>The key travels in the authorization header only, as the documented <c>ApiKey</c> scheme.</summary>
    [Fact]
    public async Task EveryRequest_CarriesTheKeyInTheHeaderOnly()
    {
        var harness = new RealtimeRegisterHarness();

        await harness.Plugin.RegisterAsync(harness.RegistrationOf(Name), CancellationToken.None);

        Assert.All(harness.Server.Requests, request =>
        {
            Assert.Equal("ApiKey " + RealtimeRegisterHarness.ApiKey, request.Authorization);
            Assert.DoesNotContain(RealtimeRegisterHarness.ApiKey, request.PathAndQuery, StringComparison.Ordinal);
            Assert.DoesNotContain(RealtimeRegisterHarness.ApiKey, request.Body, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// A refused transfer logs no authorization code, no contact and no vendor message, and the code is sent in the
    /// body only.
    /// </summary>
    [Fact]
    public async Task TransferAsync_Refused_LogsNoCodeNoContactAndNoVendorMessage()
    {
        var harness = new RealtimeRegisterHarness();
        const string code = "Secret-Code-55";
        var context = new RegistrarTransferContext(harness.Connection(), Name, code, false, FakeContacts.Host());

        await harness.Plugin.TransferAsync(context, CancellationToken.None);

        var lines = string.Join('\n', harness.Logger.Entries.Select(entry => entry.Message));
        Assert.NotEmpty(lines);
        Assert.DoesNotContain(code, lines, StringComparison.Ordinal);
        Assert.DoesNotContain("jane.doe@example.test", lines, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeRealtimeRegisterServer.MessageMarker, lines, StringComparison.Ordinal);
        Assert.DoesNotContain(code, string.Join('\n', harness.Server.Requests.Select(r => r.PathAndQuery)));
    }

    /// <summary>A server error throws a message with the operation and the status, never the body.</summary>
    [Fact]
    public async Task GetEppCodeAsync_ServerError_ThrowsWithoutTheBody()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.Interceptor = _ => FakeRealtimeRegisterServer.Error(
            HttpStatusCode.BadGateway,
            "ProviderConnectionError");

        var thrown = await Assert.ThrowsAsync<RealtimeRegisterUnavailableException>(
            () => harness.Plugin.GetEppCodeAsync(harness.ContextOf(Name), CancellationToken.None));

        Assert.Contains("GetDomain", thrown.Message, StringComparison.Ordinal);
        Assert.Contains("502", thrown.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeRealtimeRegisterServer.MessageMarker, thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>The records that carry a secret or personal data print it masked.</summary>
    [Fact]
    public void ThePrintedRecords_HideTheSecrets()
    {
        var connection = RealtimeRegisterConnection.TryCreate(new RealtimeRegisterHarness().Connection())
            ?? throw new InvalidOperationException("The test account is not usable.");
        var contact = RealtimeRegisterContact.TryFrom(FakeContacts.Host())
            ?? throw new InvalidOperationException("The test contact is not usable.");
        var transfer = new RealtimeRegisterTransfer(
            new RealtimeRegisterDomainName(Name),
            "Secret-Code-55",
            12,
            false,
            new RealtimeRegisterContactHandles("a-1", "a-1", "a-1", "a-1"));

        RegistrarContract.AssertHidesSecrets(connection, RealtimeRegisterHarness.ApiKey);
        RegistrarContract.AssertHidesSecrets(contact, "Jane Doe", "jane.doe@example.test", "+1.5550100");
        RegistrarContract.AssertHidesSecrets(transfer, "Secret-Code-55");
    }
}
