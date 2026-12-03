namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>The one place that turns an amount of the API, an integer number of cents, into an exact amount.</summary>
internal static class RealtimeRegisterMoney
{
    /// <summary>Converts cents to an amount of the currency.</summary>
    /// <param name="cents">The amount in cents, as the API writes it.</param>
    /// <returns>The exact amount, never rounded.</returns>
    public static decimal FromCents(long cents)
    {
        return cents / RealtimeRegisterLimits.CentsPerUnit;
    }
}
