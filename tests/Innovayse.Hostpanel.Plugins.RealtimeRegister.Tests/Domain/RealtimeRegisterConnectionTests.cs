using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Domain;

/// <summary>
/// The checked account: which handles, keys and addresses are accepted, and that the environments never mix.
/// </summary>
public sealed class RealtimeRegisterConnectionTests
{
    /// <summary>A key made up for the tests, base64 like the documented example.</summary>
    private const string Key = "AetWiqG3cMTW57dsPjFRr83R4gALWpVJ89ZE4yJ4FC4=";

    /// <summary>Builds a connection the way the host hands it over.</summary>
    /// <param name="customer">The customer handle.</param>
    /// <param name="key">The key.</param>
    /// <param name="url">The saved address.</param>
    /// <param name="testMode">The test mode.</param>
    /// <returns>The connection.</returns>
    private static RegistrarConnection Raw(string? customer, string? key, string? url = null, bool testMode = false)
    {
        return new RegistrarConnection(customer, key, url, null, testMode);
    }

    /// <summary>Each test mode picks the host of its own environment.</summary>
    [Fact]
    public void TryCreate_TestModeOnAndOff_PicksTheHostOfTheEnvironment()
    {
        Assert.Equal("api.yoursrs.com", RealtimeRegisterConnection.TryCreate(Raw("customer", Key))?.BaseUri.Host);
        Assert.Equal(
            "api.yoursrs-ote.com",
            RealtimeRegisterConnection.TryCreate(Raw("customer", Key, testMode: true))?.BaseUri.Host);
    }

    /// <summary>A saved address of the other environment, or of any other host, is refused.</summary>
    /// <param name="url">The saved address.</param>
    /// <param name="testMode">The test mode.</param>
    [Theory]
    [InlineData("https://api.yoursrs-ote.com/", false)]
    [InlineData("https://api.yoursrs.com/", true)]
    [InlineData("http://api.yoursrs.com/", false)]
    [InlineData("https://api.yoursrs.com/v2/", false)]
    [InlineData("https://evil.example.net/", false)]
    public void TryCreate_AddressOfAnotherEnvironmentOrHost_IsRefused(string url, bool testMode)
    {
        Assert.Null(RealtimeRegisterConnection.TryCreate(Raw("customer", Key, url, testMode)));
    }

    /// <summary>A handle or a key that is missing or could change a path or a header is refused.</summary>
    /// <param name="customer">The customer handle.</param>
    /// <param name="key">The key.</param>
    [Theory]
    [InlineData(null, Key)]
    [InlineData("ab", Key)]
    [InlineData("cust/../other", Key)]
    [InlineData("customer", null)]
    [InlineData("customer", "key with space")]
    [InlineData("customer", "key\r\nX-Other: 1")]
    public void TryCreate_UnusableHandleOrKey_IsRefused(string? customer, string? key)
    {
        Assert.Null(RealtimeRegisterConnection.TryCreate(Raw(customer, key)));
    }

    /// <summary>The printed connection does not show the key.</summary>
    [Fact]
    public void ToString_DoesNotShowTheKey()
    {
        var connection = RealtimeRegisterConnection.TryCreate(Raw("customer", Key));

        Assert.DoesNotContain(Key, connection?.ToString() ?? string.Empty, StringComparison.Ordinal);
    }
}
