using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>
/// The rules about DNS records in one place: which records the plugin can write, how a record of the host and a record
/// of the API map onto each other, when two records are the same, and how the record list of a zone changes. The API
/// updates a zone by its whole record list and gives no id to a single record, so a record is found by its type, name
/// and value, and every change keeps the records it does not touch, those of types the host cannot show included.
/// </summary>
internal static class RealtimeRegisterDnsRecords
{
    /// <summary>The highest priority of an MX or SRV record.</summary>
    private const int MaxPriority = 65535;

    /// <summary>The record types the host can represent, with the word the API uses for each.</summary>
    private static readonly IReadOnlyDictionary<RegistrarDnsRecordType, string> Words =
        new Dictionary<RegistrarDnsRecordType, string>
        {
            [RegistrarDnsRecordType.A] = "A",
            [RegistrarDnsRecordType.Aaaa] = "AAAA",
            [RegistrarDnsRecordType.Cname] = "CNAME",
            [RegistrarDnsRecordType.Mx] = "MX",
            [RegistrarDnsRecordType.Txt] = "TXT",
            [RegistrarDnsRecordType.Ns] = "NS",
            [RegistrarDnsRecordType.Srv] = "SRV",
            [RegistrarDnsRecordType.Caa] = "CAA",
        };

    /// <summary>Tells whether a record is one the plugin can send.</summary>
    /// <param name="record">The record.</param>
    /// <returns>
    /// True for a type the API documents, a valid name, a value of one line, a TTL of zero or more and, for MX and SRV,
    /// a priority of 0 to 65535, which the API requires for those types.
    /// </returns>
    public static bool IsAcceptable(RegistrarDnsRecord record)
    {
        return Words.ContainsKey(record.Type)
            && RealtimeRegisterHostName.IsRecordName(record.Host)
            && !string.IsNullOrWhiteSpace(record.Value)
            && !record.Value.Any(char.IsControl)
            && record.Ttl >= 0
            && (!HasPriority(record.Type) || record.Priority is >= 0 and <= MaxPriority);
    }

    /// <summary>Tells whether a record can be looked for: a type the plugin knows and a valid name.</summary>
    /// <param name="record">The record.</param>
    /// <returns>True when the record can be matched against a zone.</returns>
    public static bool CanBeFound(RegistrarDnsRecord record)
    {
        return Words.ContainsKey(record.Type) && RealtimeRegisterHostName.IsRecordName(record.Host);
    }

    /// <summary>Converts a record of the API to the host's shape.</summary>
    /// <param name="record">The record as the API keeps it.</param>
    /// <param name="domain">The domain the zone belongs to.</param>
    /// <returns>
    /// The record, or null for a type the host cannot represent or a name outside the zone; such a record is kept in
    /// the
    /// zone untouched.
    /// </returns>
    public static RegistrarDnsRecord? ToRegistrar(RealtimeRegisterZoneRecord record, RealtimeRegisterDomainName domain)
    {
        var host = RelativeName(record.Name, domain);
        if (TypeOf(record.Type) is not { } type || host is null)
        {
            return null;
        }

        return new RegistrarDnsRecord(
            null,
            type,
            host,
            record.Content,
            record.Ttl ?? 0,
            HasPriority(type) ? record.Prio : null);
    }

    /// <summary>Finds the record type of a type word of the API, by exact ordinal match.</summary>
    /// <param name="word">The type word.</param>
    /// <returns>The type, or null for a word the host has no type for.</returns>
    private static RegistrarDnsRecordType? TypeOf(string word)
    {
        foreach (var pair in Words)
        {
            if (string.Equals(pair.Value, word, StringComparison.Ordinal))
            {
                return pair.Key;
            }
        }

        return null;
    }

    /// <summary>Converts a record of the host to the API's shape.</summary>
    /// <param name="record">The record, which <see cref="IsAcceptable"/> accepted.</param>
    /// <param name="domain">The domain the zone belongs to.</param>
    /// <returns>The record with its full name; a TTL of zero leaves the default of the zone.</returns>
    public static RealtimeRegisterZoneRecord ToZone(RegistrarDnsRecord record, RealtimeRegisterDomainName domain)
    {
        var name = record.Host == RealtimeRegisterHostName.Apex
            ? domain.Name
            : record.Host.ToLowerInvariant() + "." + domain.Name;
        return new RealtimeRegisterZoneRecord(
            name,
            Words[record.Type],
            record.Value.Trim(),
            record.Ttl == 0 ? null : record.Ttl,
            HasPriority(record.Type) ? record.Priority : null);
    }

    /// <summary>Tells whether two records of the host are the same record: type, name and value.</summary>
    /// <param name="first">The first record.</param>
    /// <param name="second">The second record.</param>
    /// <returns>
    /// True when type and name agree, the priority agrees for MX and SRV, and the value agrees: a text record exactly,
    /// any other value ignoring case and a trailing dot.
    /// </returns>
    public static bool Same(RegistrarDnsRecord first, RegistrarDnsRecord second)
    {
        if (first.Type != second.Type || !string.Equals(first.Host, second.Host, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (HasPriority(first.Type) && first.Priority != second.Priority)
        {
            return false;
        }

        return first.Type == RegistrarDnsRecordType.Txt
            ? string.Equals(first.Value.Trim(), second.Value.Trim(), StringComparison.Ordinal)
            : string.Equals(Plain(first.Value), Plain(second.Value), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Tells whether a record the zone holds already has the content that was asked for.</summary>
    /// <param name="held">The record the zone holds.</param>
    /// <param name="wanted">The record asked for. A TTL of zero means any TTL.</param>
    /// <returns>True when it is the same record and the TTL agrees or was not asked for.</returns>
    public static bool Satisfies(RegistrarDnsRecord held, RegistrarDnsRecord wanted)
    {
        return Same(held, wanted) && (wanted.Ttl == 0 || held.Ttl == wanted.Ttl);
    }

    /// <summary>Lists the records of a zone the host can represent.</summary>
    /// <param name="zone">The records as the API keeps them.</param>
    /// <param name="domain">The domain the zone belongs to.</param>
    /// <returns>The records in the host's shape.</returns>
    public static IReadOnlyList<RegistrarDnsRecord> Visible(
        IReadOnlyList<RealtimeRegisterZoneRecord> zone,
        RealtimeRegisterDomainName domain)
    {
        return zone.Select(record => ToRegistrar(record, domain)).OfType<RegistrarDnsRecord>().ToList();
    }

    /// <summary>Tells whether a zone holds a record the same as the given one.</summary>
    /// <param name="zone">The records as the API keeps them.</param>
    /// <param name="domain">The domain the zone belongs to.</param>
    /// <param name="record">The record looked for.</param>
    /// <returns>True when one record is the same.</returns>
    public static bool Holds(
        IReadOnlyList<RealtimeRegisterZoneRecord> zone,
        RealtimeRegisterDomainName domain,
        RegistrarDnsRecord record)
    {
        return Visible(zone, domain).Any(held => Same(held, record));
    }

    /// <summary>Tells whether a zone holds a record with the wanted content.</summary>
    /// <param name="zone">The records as the API keeps them.</param>
    /// <param name="domain">The domain the zone belongs to.</param>
    /// <param name="wanted">The wanted record.</param>
    /// <returns>True when one record satisfies it.</returns>
    public static bool HoldsContent(
        IReadOnlyList<RealtimeRegisterZoneRecord> zone,
        RealtimeRegisterDomainName domain,
        RegistrarDnsRecord wanted)
    {
        return Visible(zone, domain).Any(held => Satisfies(held, wanted));
    }

    /// <summary>Builds the record list of a zone with one record added at the end.</summary>
    /// <param name="zone">The records as the API keeps them.</param>
    /// <param name="domain">The domain the zone belongs to.</param>
    /// <param name="record">The record to add.</param>
    /// <returns>The new list.</returns>
    public static IReadOnlyList<RealtimeRegisterZoneRecord> Added(
        IReadOnlyList<RealtimeRegisterZoneRecord> zone,
        RealtimeRegisterDomainName domain,
        RegistrarDnsRecord record)
    {
        return [.. zone, ToZone(record, domain)];
    }

    /// <summary>Builds the record list of a zone without the records the same as the given one.</summary>
    /// <param name="zone">The records as the API keeps them.</param>
    /// <param name="domain">The domain the zone belongs to.</param>
    /// <param name="record">The record to remove.</param>
    /// <returns>The new list; every other record, of any type, is kept in its place.</returns>
    public static IReadOnlyList<RealtimeRegisterZoneRecord> Without(
        IReadOnlyList<RealtimeRegisterZoneRecord> zone,
        RealtimeRegisterDomainName domain,
        RegistrarDnsRecord record)
    {
        return zone.Where(held => ToRegistrar(held, domain) is not { } visible || !Same(visible, record)).ToList();
    }

    /// <summary>Builds the record list of a zone with one record changed in its place.</summary>
    /// <param name="zone">The records as the API keeps them.</param>
    /// <param name="domain">The domain the zone belongs to.</param>
    /// <param name="current">The record to change, which the zone holds.</param>
    /// <param name="updated">The content it should have.</param>
    /// <returns>
    /// The new list. When another record already has the updated content, the current one is only removed, so the zone
    /// never holds the same record twice.
    /// </returns>
    public static IReadOnlyList<RealtimeRegisterZoneRecord> Replaced(
        IReadOnlyList<RealtimeRegisterZoneRecord> zone,
        RealtimeRegisterDomainName domain,
        RegistrarDnsRecord current,
        RegistrarDnsRecord updated)
    {
        var placed = zone.Any(held => ToRegistrar(held, domain) is { } visible
            && !Same(visible, current)
            && Satisfies(visible, updated));
        var result = new List<RealtimeRegisterZoneRecord>();
        foreach (var held in zone)
        {
            if (ToRegistrar(held, domain) is not { } visible || !Same(visible, current))
            {
                result.Add(held);
            }
            else if (!placed)
            {
                result.Add(ToZone(updated, domain));
                placed = true;
            }
        }

        return result;
    }

    /// <summary>Tells whether a type carries a priority besides its content.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>True for MX and SRV.</returns>
    private static bool HasPriority(RegistrarDnsRecordType type)
    {
        return type is RegistrarDnsRecordType.Mx or RegistrarDnsRecordType.Srv;
    }

    /// <summary>Turns the full name of a record into the name relative to the zone.</summary>
    /// <param name="name">The full name, as the API writes it.</param>
    /// <param name="domain">The domain the zone belongs to.</param>
    /// <returns>The apex sign, the labels before the domain, or null for a name outside the zone.</returns>
    private static string? RelativeName(string name, RealtimeRegisterDomainName domain)
    {
        var full = name.Trim().TrimEnd('.').ToLowerInvariant();
        if (full == domain.Name)
        {
            return RealtimeRegisterHostName.Apex;
        }

        var suffix = "." + domain.Name;
        return full.EndsWith(suffix, StringComparison.Ordinal) ? full[..^suffix.Length] : null;
    }

    /// <summary>Puts a record value in the form two values are compared in.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The value without surrounding white space or a trailing dot.</returns>
    private static string Plain(string value)
    {
        return value.Trim().TrimEnd('.');
    }
}
