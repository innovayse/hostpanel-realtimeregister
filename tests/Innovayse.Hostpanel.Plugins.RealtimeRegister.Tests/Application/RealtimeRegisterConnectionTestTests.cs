using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Application;

/// <summary>The connection test with the saved credentials, and the status report built from it.</summary>
public sealed class RealtimeRegisterConnectionTestTests
{
    /// <summary>The saved handle and key reach the credit of the customer, which changes nothing.</summary>
    [Fact]
    public async Task TestConnectionAsync_GoodCredentials_IsConnectedThroughTheCreditRead()
    {
        var harness = new RealtimeRegisterHarness();

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(harness.Connection()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Connected, result.Outcome);
        var request = Assert.Single(harness.Server.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/v2/customers/examplecustomer/credit", request.Path);
    }

    /// <summary>A key the vendor refuses is an authentication failure.</summary>
    [Fact]
    public async Task TestConnectionAsync_WrongKey_IsAuthenticationFailed()
    {
        var harness = new RealtimeRegisterHarness();

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(harness.Connection() with { ApiKey = "d3Jvbmc=" }),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, result.Outcome);
    }

    /// <summary>A customer the key does not belong to is an authentication failure.</summary>
    [Fact]
    public async Task TestConnectionAsync_OtherCustomer_IsAuthenticationFailed()
    {
        var harness = new RealtimeRegisterHarness();

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(harness.Connection() with { AccountName = "othercustomer" }),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, result.Outcome);
    }

    /// <summary>A missing handle is not configured, and nothing is sent.</summary>
    [Fact]
    public async Task TestConnectionAsync_NoHandle_IsNotConfiguredAndSendsNothing()
    {
        var harness = new RealtimeRegisterHarness();

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(harness.Connection() with { AccountName = null }),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.NotConfigured, result.Outcome);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// A vendor that is down answers unreachable instead of throwing, and logs only the exception type.
    /// </summary>
    [Fact]
    public async Task TestConnectionAsync_VendorDown_IsUnreachable()
    {
        var harness = new RealtimeRegisterHarness();
        harness.Server.Interceptor = _ => FakeRealtimeRegisterServer.Error(
            HttpStatusCode.ServiceUnavailable,
            "ProviderUnavailable");

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(harness.Connection()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
        Assert.Contains("RealtimeRegisterUnavailableException", Assert.Single(harness.Logger.Entries).Message);
    }

    /// <summary>
    /// The test mode reaches the OT&amp;E host only, and the report says the environment is a test one.
    /// </summary>
    [Fact]
    public async Task GetStatusAsync_TestMode_ReachesTheTestHostAndIsDegraded()
    {
        var server = new FakeRealtimeRegisterServer(
            RealtimeRegisterHarness.Customer,
            RealtimeRegisterHarness.ApiKey,
            RealtimeRegisterHarness.Now);
        var settings = new Dictionary<string, string?>
        {
            ["integration:realtimeregister:customer_handle"] = RealtimeRegisterHarness.Customer,
            ["integration:realtimeregister:api_key"] = RealtimeRegisterHarness.ApiKey,
            ["integration:realtimeregister:test_mode"] = "true",
        };
        var plugin = new RealtimeRegisterRegistrarPlugin(
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
            new RecordingLogger<RealtimeRegisterRegistrarPlugin>(),
            new FakeTransport(server));

        var report = await plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Degraded, report.Health);
        Assert.Equal(RealtimeRegisterStatusReports.TestEnvironment, report.Detail);
        Assert.Equal("api.yoursrs-ote.com", Assert.Single(server.Requests).Host);
    }
}
