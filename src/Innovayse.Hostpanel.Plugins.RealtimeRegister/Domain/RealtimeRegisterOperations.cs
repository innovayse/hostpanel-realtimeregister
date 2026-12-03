namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>
/// The names of the calls the plugin makes to Realtime Register. They are the plugin's own words: they appear in log
/// lines and in the message of an exception, and they never carry a domain, a contact or a credential.
/// </summary>
internal static class RealtimeRegisterOperations
{
    /// <summary>Reads one domain of the account.</summary>
    public const string GetDomain = "GetDomain";

    /// <summary>Asks whether a domain can be registered.</summary>
    public const string CheckAvailability = "CheckAvailability";

    /// <summary>Creates a contact under the customer.</summary>
    public const string CreateContact = "CreateContact";

    /// <summary>Reads a contact of the customer.</summary>
    public const string GetContact = "GetContact";

    /// <summary>Registers a domain.</summary>
    public const string Register = "Register";

    /// <summary>Starts an incoming transfer.</summary>
    public const string Transfer = "Transfer";

    /// <summary>Reads the most recent transfer of a domain.</summary>
    public const string GetTransfer = "GetTransfer";

    /// <summary>Renews a domain.</summary>
    public const string Renew = "Renew";

    /// <summary>Changes the nameservers, the switches, the statuses or the contacts of a domain.</summary>
    public const string UpdateDomain = "UpdateDomain";

    /// <summary>Reads the DNS zone of a domain.</summary>
    public const string GetZone = "GetZone";

    /// <summary>Writes the records of the DNS zone of a domain.</summary>
    public const string UpdateZone = "UpdateZone";

    /// <summary>Cancels a process, such as an incoming transfer.</summary>
    public const string CancelProcess = "CancelProcess";

    /// <summary>Reads the credit of the customer, the cheapest read that proves the key works.</summary>
    public const string GetCredit = "GetCredit";
}
