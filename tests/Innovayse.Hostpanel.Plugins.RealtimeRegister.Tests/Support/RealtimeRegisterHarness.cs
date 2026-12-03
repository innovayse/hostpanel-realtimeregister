using System.Text.Json.Nodes;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

/// <summary>
/// The plugin wired to a fake Realtime Register exactly as the host wires it, with a clock the test moves, and the
/// connection, domains and contexts the tests need. Nothing here is mocked: the plugin and its client are real.
/// </summary>
internal sealed class RealtimeRegisterHarness
{
    /// <summary>The customer handle the fake accepts. Made up.</summary>
    public const string Customer = "examplecustomer";

    /// <summary>The API key the fake accepts, base64 like the documented example. Made up.</summary>
    public const string ApiKey = "dGVzdC1rZXktMDAwMQ==";

    /// <summary>The handle of the registrant contact every held domain points at.</summary>
    public const string RegistrantHandle = "registrant-1";

    /// <summary>The moment the clock of the plugin shows.</summary>
    public static readonly DateTimeOffset Now = new(2026, 11, 12, 10, 0, 0, TimeSpan.Zero);

    /// <summary>The longest a call may take in the harness; the clock must be advanced past it to miss it.</summary>
    public static readonly TimeSpan Deadline = TimeSpan.FromSeconds(30);

    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterHarness"/> class.</summary>
    public RealtimeRegisterHarness()
    {
        Time = new FakeTimeProvider(Now);
        Server = new FakeRealtimeRegisterServer(Customer, ApiKey, Now);
        Server.Contacts[RegistrantHandle] = new JsonObject
        {
            ["customer"] = Customer,
            ["handle"] = RegistrantHandle,
            ["brand"] = "default",
            ["name"] = "Jane Doe",
            ["organization"] = "Example Trading",
            ["addressLine"] = new JsonArray("1 Example Street", "Suite 2"),
            ["postalCode"] = "12345",
            ["city"] = "Example City",
            ["state"] = "Example State",
            ["country"] = "US",
            ["email"] = "jane.doe@example.test",
            ["voice"] = "+1.5550100",
        };
        Logger = new RecordingLogger<RealtimeRegisterRegistrarPlugin>();
        Plugin = new RealtimeRegisterRegistrarPlugin(
            new ConfigurationBuilder().Build(),
            Logger,
            new FakeTransport(Server),
            Deadline,
            Time);
    }

    /// <summary>Gets the clock of the plugin, which shows <see cref="Now"/> until a test advances it.</summary>
    public FakeTimeProvider Time { get; }

    /// <summary>Gets the fake Realtime Register.</summary>
    public FakeRealtimeRegisterServer Server { get; }

    /// <summary>Gets the logger the plugin writes to.</summary>
    public RecordingLogger<RealtimeRegisterRegistrarPlugin> Logger { get; }

    /// <summary>Gets the plugin under test.</summary>
    public RealtimeRegisterRegistrarPlugin Plugin { get; }

    /// <summary>Builds the account the way the host hands it over.</summary>
    /// <param name="testMode">Whether the test environment was asked for.</param>
    /// <returns>The connection.</returns>
    public RegistrarConnection Connection(bool testMode = false)
    {
        return new RegistrarConnection(Customer, ApiKey, null, null, testMode);
    }

    /// <summary>Builds a domain the way the host names it.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The domain, with the name as its reference.</returns>
    public RegistrarDomain DomainOf(string name)
    {
        return new RegistrarDomain(name, name);
    }

    /// <summary>Builds the context of an operation on one domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The context.</returns>
    public RegistrarDomainContext ContextOf(string name)
    {
        return new RegistrarDomainContext(Connection(), DomainOf(name));
    }

    /// <summary>Builds a registration of a name with the standard contact.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The context.</returns>
    public RegistrarRegisterContext RegistrationOf(string name)
    {
        return new RegistrarRegisterContext(
            Connection(),
            name,
            1,
            false,
            true,
            ["ns1.example.net", "ns2.example.net"],
            FakeContacts.Host());
    }

    /// <summary>Puts a domain in the account.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="setup">Changes the domain before it is stored, or null.</param>
    /// <returns>The domain, which the test may change further.</returns>
    public FakeDomain Hold(string name, Action<FakeDomain>? setup = null)
    {
        var domain = new FakeDomain();
        setup?.Invoke(domain);
        Server.AddDomain(name, domain);
        return domain;
    }
}
