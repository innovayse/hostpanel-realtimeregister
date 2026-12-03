namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>The limits the plugin applies itself, so a bad input is refused before anything is sent.</summary>
internal static class RealtimeRegisterLimits
{
    /// <summary>The shortest name, label or error type the plugin accepts.</summary>
    public const int MinLength = 1;

    /// <summary>The fewest years a registration, a transfer or a renewal may cover.</summary>
    public const int MinYears = 1;

    /// <summary>
    /// The most years a registration, a transfer or a renewal may cover; a renewal takes 120 months at most.
    /// </summary>
    public const int MaxYears = 10;

    /// <summary>The months of one year; the API counts every period in months.</summary>
    public const int MonthsPerYear = 12;

    /// <summary>The most nameservers a domain may have; the API takes ten at most.</summary>
    public const int MaxNameservers = 10;

    /// <summary>The longest domain name, in characters, without a trailing dot.</summary>
    public const int MaxNameLength = 253;

    /// <summary>The longest label of a domain name, in characters.</summary>
    public const int MaxLabelLength = 63;

    /// <summary>The shortest customer or contact handle the API accepts.</summary>
    public const int MinHandleLength = 3;

    /// <summary>The longest customer or contact handle the API accepts.</summary>
    public const int MaxHandleLength = 40;

    /// <summary>The longest API key the plugin sends in the authorization header, in characters.</summary>
    public const int MaxApiKeyLength = 256;

    /// <summary>The longest authorization code the API accepts, in characters.</summary>
    public const int MaxAuthCodeLength = 64;

    /// <summary>The most address lines a contact may have.</summary>
    public const int MaxAddressLines = 3;

    /// <summary>The longest name, organization, address line, city or state of a contact, in characters.</summary>
    public const int MaxContactText = 255;

    /// <summary>The longest postal code of a contact, in characters.</summary>
    public const int MaxPostalCode = 16;

    /// <summary>The shortest e-mail address of a contact, in characters.</summary>
    public const int MinEmailLength = 6;

    /// <summary>The cents of one unit of a currency; every price of the API is an integer number of cents.</summary>
    public const decimal CentsPerUnit = 100m;

    /// <summary>The most bytes of one answer the plugin reads; a longer answer is not Realtime Register's.</summary>
    public const int MaxResponseBytes = 4 * 1024 * 1024;

    /// <summary>The longest a whole call may take, from the request to the last byte of the answer.</summary>
    public static readonly TimeSpan ResponseDeadline = TimeSpan.FromSeconds(30);
}
