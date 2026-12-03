using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;

/// <summary>
/// Turns the answer of the connection test into the report the admin sees on the Integrations page. A detail never
/// carries the key or a word Realtime Register wrote.
/// </summary>
internal static class RealtimeRegisterStatusReports
{
    /// <summary>Says the production account works.</summary>
    public const string Live = "Connected to the Realtime Register production API.";

    /// <summary>Says the OT&amp;E account works.</summary>
    public const string TestEnvironment =
        "Connected to the Realtime Register OT&E test environment, where no real domain is registered. "
        + "Switch test mode off to sell domains.";

    /// <summary>Says the handle or the key is missing or unusable, or the saved address is not the API's.</summary>
    public const string NotConfigured = "The customer handle or the API key is not saved, or it is not usable.";

    /// <summary>Says Realtime Register refused the key, and names the usual causes.</summary>
    public const string AccessDenied =
        "Realtime Register refused the API key for this customer handle. Check that the key belongs to the right "
        + "environment and that the handle is the customer the key was made for.";

    /// <summary>Says Realtime Register gave no usable answer.</summary>
    public const string Unreachable =
        "Realtime Register could not be reached or gave an answer the plugin cannot read.";

    /// <summary>Builds the report of a connection test.</summary>
    /// <param name="test">The answer of the connection test.</param>
    /// <param name="connection">The account the test ran with.</param>
    /// <returns>
    /// Healthy for a production account that works, degraded for the test environment, otherwise unavailable.
    /// </returns>
    public static PluginStatusReport From(PanelConnectionTestResult test, RegistrarConnection connection)
    {
        return test.Outcome switch
        {
            PanelConnectionOutcome.Connected => connection.TestMode
                ? new PluginStatusReport(PluginHealth.Degraded, TestEnvironment)
                : new PluginStatusReport(PluginHealth.Healthy, Live),
            PanelConnectionOutcome.NotConfigured => new PluginStatusReport(PluginHealth.Unavailable, NotConfigured),
            PanelConnectionOutcome.AuthenticationFailed =>
                new PluginStatusReport(PluginHealth.Unavailable, AccessDenied),
            _ => new PluginStatusReport(PluginHealth.Unavailable, Unreachable),
        };
    }
}
