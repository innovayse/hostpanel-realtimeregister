using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>The Realtime Register account a call runs against, checked and ready to use.</summary>
/// <param name="Customer">
/// The customer handle. It is part of the paths of the customer's contacts and credit and of every registration and
/// transfer body.
/// </param>
/// <param name="ApiKey">The API key. Sent in the authorization header and nowhere else. Secret.</param>
/// <param name="BaseUri">The address of the API of the environment the test mode asked for, with an empty path.</param>
internal sealed record RealtimeRegisterConnection(string Customer, string ApiKey, Uri BaseUri)
{
    /// <summary>
    /// Builds the connection from what the host saved. A connection that cannot be used is refused here, so no call is
    /// sent with half an account, with a header that could carry more than the key, with a handle that could change a
    /// path, or to the wrong environment.
    /// </summary>
    /// <param name="connection">
    /// The account as the host hands it over. The customer handle arrives as the account name.
    /// </param>
    /// <returns>
    /// The connection, or null when the handle is not 3 to 40 of the characters the API allows in a handle, when the
    /// key
    /// is missing or holds a character outside the base64 and URL-safe base64 alphabets, or when the saved address is
    /// not
    /// the API of the environment the test mode asks for.
    /// </returns>
    public static RealtimeRegisterConnection? TryCreate(RegistrarConnection connection)
    {
        var customer = connection.AccountName?.Trim();
        var key = connection.ApiKey?.Trim();
        if (customer is null || key is null || !IsHandle(customer) || !IsKey(key))
        {
            return null;
        }

        var environment = connection.TestMode
            ? RealtimeRegisterEnvironment.Ote
            : RealtimeRegisterEnvironment.Production;
        var baseUri = ResolveBase(connection.ApiUrl, environment);
        return baseUri is null ? null : new RealtimeRegisterConnection(customer, key, baseUri);
    }

    /// <summary>Tells whether a text can be a customer or contact handle, as the API documents one.</summary>
    /// <param name="text">The trimmed text.</param>
    /// <returns>True for 3 to 40 ASCII letters, digits, hyphens, underscores, at signs and dots.</returns>
    public static bool IsHandle(string text)
    {
        return text.Length is >= RealtimeRegisterLimits.MinHandleLength and <= RealtimeRegisterLimits.MaxHandleLength
            && text.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '@' or '.');
    }

    /// <summary>Tells whether a text can be an API key.</summary>
    /// <param name="text">The trimmed text.</param>
    /// <returns>
    /// True for 1 to 256 characters of the base64 alphabet (the documented example key is base64), its URL-safe variant
    /// and the padding sign. Nothing else can reach the header, so a key can never add a header line.
    /// </returns>
    private static bool IsKey(string text)
    {
        return text.Length is >= RealtimeRegisterLimits.MinLength and <= RealtimeRegisterLimits.MaxApiKeyLength
            && text.All(character => char.IsAsciiLetterOrDigit(character)
                || character is '+' or '/' or '=' or '-' or '_');
    }

    /// <summary>
    /// Picks the API address. Only the host of the environment is accepted, so a test mode that is on can never reach
    /// the live API and a test mode that is off can never reach the test API, whatever address was saved.
    /// </summary>
    /// <param name="apiUrl">The saved address, or null for the environment's own.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The address, or null when the saved one is anything but the plain https address of that host.</returns>
    private static Uri? ResolveBase(string? apiUrl, RealtimeRegisterEnvironment environment)
    {
        var host = RealtimeRegisterEndpoints.HostOf(environment);
        var expected = new Uri(Uri.UriSchemeHttps + Uri.SchemeDelimiter + host + "/");
        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            return expected;
        }

        var accepted = Uri.TryCreate(apiUrl.Trim(), UriKind.Absolute, out var saved)
            && saved.Scheme == Uri.UriSchemeHttps
            && saved.IsDefaultPort
            && saved.UserInfo.Length == 0
            && saved.AbsolutePath == "/"
            && saved.Query.Length == 0
            && saved.Fragment.Length == 0
            && string.Equals(saved.Host, host, StringComparison.OrdinalIgnoreCase);
        return accepted ? expected : null;
    }

    /// <summary>Prints the record without its key, so the generated ToString never reveals it.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Customer = ").Append(Customer);
        builder.Append(", ApiKey = ").Append(SecretMask.Text);
        builder.Append(", BaseUri = ").Append(BaseUri);
        return true;
    }
}
