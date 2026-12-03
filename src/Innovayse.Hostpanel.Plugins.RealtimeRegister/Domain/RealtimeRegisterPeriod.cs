namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>The one place that turns the years the host counts into the months the API counts.</summary>
internal static class RealtimeRegisterPeriod
{
    /// <summary>Converts a number of years to the period of the API.</summary>
    /// <param name="years">The years the host asked for.</param>
    /// <returns>The months, or null when the years are outside 1 to 10.</returns>
    public static int? MonthsOf(int years)
    {
        return years is >= RealtimeRegisterLimits.MinYears and <= RealtimeRegisterLimits.MaxYears
            ? years * RealtimeRegisterLimits.MonthsPerYear
            : null;
    }
}
