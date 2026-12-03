using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Configuration;

/// <summary>
/// The paths of Realtime Register's REST API v2, written once. A domain name, a handle or a customer is escaped as a
/// path segment here, so no value can add a segment of its own; the callers have already checked the values as well.
/// </summary>
internal static class RealtimeRegisterPaths
{
    /// <summary>The path every domain sits under, with its trailing slash.</summary>
    private const string DomainRoot = "/v2/domains/";

    /// <summary>The path every customer sits under, with its trailing slash.</summary>
    private const string CustomerRoot = "/v2/customers/";

    /// <summary>The path every process sits under, with its trailing slash.</summary>
    private const string ProcessRoot = "/v2/processes/";

    /// <summary>The text of a query flag that is on.</summary>
    private const string FlagOn = "true";

    /// <summary>Gets the path of one domain: its details, and the registration of the name.</summary>
    /// <param name="name">The checked domain name.</param>
    /// <returns>The path.</returns>
    public static string Domain(string name)
    {
        return DomainRoot + Uri.EscapeDataString(name);
    }

    /// <summary>Gets the path of the availability check of a name.</summary>
    /// <param name="name">The checked domain name.</param>
    /// <returns>The path.</returns>
    public static string Check(string name)
    {
        return Domain(name) + "/check";
    }

    /// <summary>Gets the path of the incoming transfer and of the transfer information of a domain.</summary>
    /// <param name="name">The checked domain name.</param>
    /// <returns>The path.</returns>
    public static string Transfer(string name)
    {
        return Domain(name) + "/transfer";
    }

    /// <summary>Gets the path that renews a domain.</summary>
    /// <param name="name">The checked domain name.</param>
    /// <returns>The path.</returns>
    public static string Renew(string name)
    {
        return Domain(name) + "/renew";
    }

    /// <summary>Gets the path that updates a domain.</summary>
    /// <param name="name">The checked domain name.</param>
    /// <returns>The path.</returns>
    public static string Update(string name)
    {
        return Domain(name) + "/update";
    }

    /// <summary>Gets the path of the zone of a domain.</summary>
    /// <param name="name">The checked domain name.</param>
    /// <returns>The path.</returns>
    public static string Zone(string name)
    {
        return Domain(name) + "/zone";
    }

    /// <summary>Gets the path that updates the zone of a domain.</summary>
    /// <param name="name">The checked domain name.</param>
    /// <returns>The path.</returns>
    public static string ZoneUpdate(string name)
    {
        return Zone(name) + "/update";
    }

    /// <summary>Gets the path of one contact of a customer.</summary>
    /// <param name="customer">The checked customer handle.</param>
    /// <param name="handle">The checked contact handle.</param>
    /// <returns>The path.</returns>
    public static string Contact(string customer, string handle)
    {
        return CustomerRoot + Uri.EscapeDataString(customer) + "/contacts/" + Uri.EscapeDataString(handle);
    }

    /// <summary>Gets the path of the credit of a customer.</summary>
    /// <param name="customer">The checked customer handle.</param>
    /// <returns>The path.</returns>
    public static string Credit(string customer)
    {
        return CustomerRoot + Uri.EscapeDataString(customer) + "/credit";
    }

    /// <summary>Gets the path of one process.</summary>
    /// <param name="processId">The id of the process.</param>
    /// <returns>The path.</returns>
    public static string Process(long processId)
    {
        return ProcessRoot + processId.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Adds a query flag that is on to a path.</summary>
    /// <param name="path">The path.</param>
    /// <param name="key">The query key.</param>
    /// <returns>The path and the query.</returns>
    public static string WithFlag(string path, string key)
    {
        return path + "?" + key + "=" + FlagOn;
    }
}
