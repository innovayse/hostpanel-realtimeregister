using System.Security.Cryptography;
using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;
using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>
/// A contact in the shape the API keeps it: one name, up to three address lines and a phone in the API's format. It is
/// personal data, so the generated ToString prints every member except the country masked.
/// </summary>
/// <param name="Name">The full name, 1 to 255 characters.</param>
/// <param name="Organization">The organization, or null for a private person.</param>
/// <param name="AddressLines">The address lines, one to three, each 1 to 255 characters.</param>
/// <param name="PostalCode">The postal code, 1 to 16 characters.</param>
/// <param name="City">The city.</param>
/// <param name="State">The state or region, or null when there is none.</param>
/// <param name="Country">The ISO 3166 alpha-2 country code in upper case.</param>
/// <param name="Email">The e-mail address.</param>
/// <param name="Voice">The phone, as <c>+CC.NNNN</c>.</param>
internal sealed record RealtimeRegisterContact(
    string Name,
    string? Organization,
    IReadOnlyList<string> AddressLines,
    string PostalCode,
    string City,
    string? State,
    string Country,
    string Email,
    string Voice)
{
    /// <summary>The start of every contact handle the plugin creates.</summary>
    public const string HandlePrefix = "hp-";

    /// <summary>The hexadecimal characters of the content hash kept in a handle.</summary>
    private const int HandleHashLength = 32;

    /// <summary>The length of an ISO 3166 alpha-2 country code.</summary>
    private const int CountryCodeLength = 2;

    /// <summary>The character that separates the fields of the fingerprint; it cannot occur in a field.</summary>
    private const char FieldSeparator = '\u001F';

    /// <summary>The character that separates the address lines in the fingerprint; it cannot occur in a line.</summary>
    private const char LineSeparator = '\u001E';

    /// <summary>
    /// Gets the handle of the contact: the prefix and the start of the SHA-256 of its fields. Two contacts with the
    /// same
    /// fields have the same handle, so creating the contact again after a lost answer finds the one already made, and a
    /// contact whose handle the domain holds already has these fields.
    /// </summary>
    public string Handle
    {
        get
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(Fingerprint()));
            return HandlePrefix + Convert.ToHexString(hash)[..HandleHashLength].ToLowerInvariant();
        }
    }

    /// <summary>Converts a contact the host sent, checking every field the API requires.</summary>
    /// <param name="contact">The contact. Personal data: it is read here and never written anywhere.</param>
    /// <returns>
    /// The contact, or null when a required field is missing or too long, the country is not two letters, the e-mail is
    /// shorter than six characters, or the phone cannot be put in the API's format: from its parts when the host sent
    /// them,
    /// otherwise from its text, which must already carry the dot.
    /// </returns>
    public static RealtimeRegisterContact? TryFrom(RegistrarContact contact)
    {
        var name = (contact.FirstName.Trim() + " " + contact.LastName.Trim()).Trim();
        var lines = new[] { contact.Address1, contact.Address2 }
            .Select(line => line?.Trim())
            .OfType<string>()
            .Where(line => line.Length > 0)
            .ToList();
        var country = contact.Country.Trim().ToUpperInvariant();
        var email = contact.Email.Trim();
        var voice = RealtimeRegisterPhone.From(contact);
        var candidate = new RealtimeRegisterContact(
            name,
            NullWhenBlank(contact.Organization),
            lines,
            contact.PostalCode.Trim(),
            contact.City.Trim(),
            NullWhenBlank(contact.State),
            country,
            email,
            voice ?? string.Empty);
        return voice is not null && candidate.IsComplete() ? candidate : null;
    }

    /// <summary>
    /// Converts the contact to the host's shape. The API keeps one name, so the first word becomes the first name and
    /// the rest the last name; a name of one word has an empty last name.
    /// </summary>
    /// <returns>The contact as the host holds one.</returns>
    public RegistrarContact ToRegistrar()
    {
        var space = Name.IndexOf(' ');
        var first = space < 0 ? Name : Name[..space];
        var last = space < 0 ? string.Empty : Name[(space + 1)..].Trim();
        return new RegistrarContact(
            first,
            last,
            Organization,
            Email,
            Voice,
            AddressLines.Count > 0 ? AddressLines[0] : string.Empty,
            AddressLines.Count > 1 ? string.Join(", ", AddressLines.Skip(1)) : null,
            City,
            State ?? string.Empty,
            PostalCode,
            Country);
    }

    /// <summary>Tells whether every field is within what the API documents.</summary>
    /// <returns>True when the contact can be sent.</returns>
    private bool IsComplete()
    {
        return IsText(Name, RealtimeRegisterLimits.MaxContactText)
            && (Organization is null || Organization.Length <= RealtimeRegisterLimits.MaxContactText)
            && AddressLines.Count is >= 1 and <= RealtimeRegisterLimits.MaxAddressLines
            && AddressLines.All(line => IsText(line, RealtimeRegisterLimits.MaxContactText))
            && IsText(PostalCode, RealtimeRegisterLimits.MaxPostalCode)
            && IsText(City, RealtimeRegisterLimits.MaxContactText)
            && (State is null || State.Length <= RealtimeRegisterLimits.MaxContactText)
            && Country.Length == CountryCodeLength
            && Country.All(char.IsAsciiLetterUpper)
            && Email.Length is >= RealtimeRegisterLimits.MinEmailLength and <= RealtimeRegisterLimits.MaxContactText
            && Email.Contains('@');
    }

    /// <summary>Builds the one text that stands for every field, the input of the handle.</summary>
    /// <returns>The fields joined by a separator that no field contains.</returns>
    private string Fingerprint()
    {
        return string.Join(
            FieldSeparator,
            Name,
            Organization ?? string.Empty,
            string.Join(LineSeparator, AddressLines),
            PostalCode,
            City,
            State ?? string.Empty,
            Country,
            Email,
            Voice);
    }

    /// <summary>Tells whether a text is filled and not too long.</summary>
    /// <param name="text">The trimmed text.</param>
    /// <param name="max">The most characters allowed.</param>
    /// <returns>True for 1 to <paramref name="max"/> characters without a control character.</returns>
    private static bool IsText(string text, int max)
    {
        return text.Length >= RealtimeRegisterLimits.MinLength && text.Length <= max && !text.Any(char.IsControl);
    }

    /// <summary>Trims an optional text.</summary>
    /// <param name="text">The text, possibly null.</param>
    /// <returns>The trimmed text, or null when nothing is left.</returns>
    private static string? NullWhenBlank(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    /// <summary>Prints the record with every personal member masked; the country alone is shown.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Name = ").Append(SecretMask.Text);
        builder.Append(", Organization = ").Append(SecretMask.Text);
        builder.Append(", AddressLines = ").Append(SecretMask.Text);
        builder.Append(", PostalCode = ").Append(SecretMask.Text);
        builder.Append(", City = ").Append(SecretMask.Text);
        builder.Append(", State = ").Append(SecretMask.Text);
        builder.Append(", Country = ").Append(Country);
        builder.Append(", Email = ").Append(SecretMask.Text);
        builder.Append(", Voice = ").Append(SecretMask.Text);
        return true;
    }
}
