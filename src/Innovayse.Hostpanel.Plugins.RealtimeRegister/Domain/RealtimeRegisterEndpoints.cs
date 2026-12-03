using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>
/// The only two hosts the plugin talks to, one for each environment, as the API access page names them.
/// </summary>
internal static class RealtimeRegisterEndpoints
{
    /// <summary>The host of the live API.</summary>
    public const string ProductionHost = "api.yoursrs.com";

    /// <summary>The host of the OT&amp;E test API.</summary>
    public const string OteHost = "api.yoursrs-ote.com";

    /// <summary>Gets the host an environment talks to.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The host name, without a scheme.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="environment"/> is not a defined value.</exception>
    public static string HostOf(RealtimeRegisterEnvironment environment)
    {
        return environment switch
        {
            RealtimeRegisterEnvironment.Production => ProductionHost,
            RealtimeRegisterEnvironment.Ote => OteHost,
            _ => throw new ArgumentOutOfRangeException(
                nameof(environment),
                environment,
                "Not a Realtime Register environment."),
        };
    }
}
