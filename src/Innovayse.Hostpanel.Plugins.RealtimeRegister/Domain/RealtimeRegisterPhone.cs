using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>
/// The phone format of the API: a plus, the country calling code, a dot and the subscriber number, such as
/// <c>+31.384530759</c>, 4 to 17 characters. A host that sends the number in parts
/// (<see cref="RegistrarContact.PhoneNumber"/>)
/// is formatted from them; otherwise the country calling code cannot be told apart from the number in the text without
/// the dot, so only a text phone that already carries the dot is accepted.
/// </summary>
internal static class RealtimeRegisterPhone
{
    /// <summary>The shortest phone the API accepts, in characters.</summary>
    private const int MinLength = 4;

    /// <summary>The longest phone the API accepts, in characters.</summary>
    private const int MaxLength = 17;

    /// <summary>The longest country calling code, in digits.</summary>
    private const int MaxCountryCodeDigits = 3;

    /// <summary>The characters a user may type inside the subscriber number, which are dropped.</summary>
    private static readonly char[] Separators = [' ', '-', '(', ')'];

    /// <summary>
    /// Puts the phone of a contact in the format of the API, from its parts when the host sent them and from its text
    /// otherwise.
    /// </summary>
    /// <param name="contact">The contact. Personal data: its phone is never written anywhere.</param>
    /// <returns>The phone as <c>+CC.NNNN</c>, or null when it cannot be put in the format of the API.</returns>
    public static string? From(RegistrarContact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);

        return contact.PhoneNumber is { } parts ? FromParts(parts) : Normalize(contact.Phone);
    }

    /// <summary>Formats a phone the host has already split into its parts.</summary>
    /// <param name="parts">The country calling code and national number, valid by construction.</param>
    /// <returns>The phone as <c>+CC.NNNN</c>, or null when it is longer than the API accepts.</returns>
    public static string? FromParts(RegistrarPhone parts)
    {
        ArgumentNullException.ThrowIfNull(parts);

        var phone = parts.ToEpp();
        return phone.Length is >= MinLength and <= MaxLength ? phone : null;
    }

    /// <summary>Puts a phone written as text in the format of the API.</summary>
    /// <param name="text">The phone as the host stores it. Personal data: it is never written anywhere.</param>
    /// <returns>
    /// The phone as <c>+CC.NNNN</c>, or null when it has no plus, no dot after a country calling code of one to three
    /// digits, a character other than digits and the dropped separators, or a length outside 4 to 17.
    /// </returns>
    public static string? Normalize(string? text)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed[0] != '+')
        {
            return null;
        }

        var dot = trimmed.IndexOf('.');
        if (dot < 2 || dot - 1 > MaxCountryCodeDigits)
        {
            return null;
        }

        var country = trimmed[1..dot];
        var number = new string(trimmed[(dot + 1)..].Where(character => !Separators.Contains(character)).ToArray());
        if (!country.All(char.IsAsciiDigit) || number.Length == 0 || !number.All(char.IsAsciiDigit))
        {
            return null;
        }

        var phone = "+" + country + "." + number;
        return phone.Length is >= MinLength and <= MaxLength ? phone : null;
    }
}
