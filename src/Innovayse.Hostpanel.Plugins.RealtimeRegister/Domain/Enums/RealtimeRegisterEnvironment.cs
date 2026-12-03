namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

/// <summary>
/// The Realtime Register environment a connection talks to. The two never mix: a request meant for one must never reach
/// the other.
/// </summary>
internal enum RealtimeRegisterEnvironment
{
    /// <summary>The live API, where a registration spends real money.</summary>
    Production = 1,

    /// <summary>The OT&amp;E test API, where nothing is registered for real.</summary>
    Ote = 2,
}
