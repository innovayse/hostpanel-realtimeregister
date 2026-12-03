using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

/// <summary>
/// A Realtime Register REST API v2 written from its documentation, kept in memory behind an HTTP message handler. It
/// holds a few domains, contacts, zones and transfers of one customer, checks the API key, applies the changes it is
/// sent and records every request, so a test can ask both what the plugin answered and what it sent. The bodies use the
/// member names and status codes the documentation lists; the documentation shows no sample bodies, so the values are
/// made up.
/// </summary>
internal sealed class FakeRealtimeRegisterServer : HttpMessageHandler
{
    /// <summary>A text every error message carries, so a test can prove the message never leaves the plugin.</summary>
    public const string MessageMarker = "vendor-message-must-not-leak";

    /// <summary>The authorization header the fake accepts.</summary>
    private readonly string _authorization;

    /// <summary>The customer handle the key belongs to.</summary>
    private readonly string _customer;

    /// <summary>The moment the fake registers a domain at.</summary>
    private readonly DateTimeOffset _now;

    /// <summary>The domains of the customer, by name.</summary>
    private readonly Dictionary<string, FakeDomain> _domains = new(StringComparer.Ordinal);

    /// <summary>The most recent transfer of each domain, by name.</summary>
    private readonly Dictionary<string, FakeTransfer> _transfers = new(StringComparer.Ordinal);

    /// <summary>The number the next process gets.</summary>
    private long _nextProcess = 5000;

    /// <summary>Initializes a new instance of the <see cref="FakeRealtimeRegisterServer"/> class.</summary>
    /// <param name="customer">The customer handle the key belongs to.</param>
    /// <param name="apiKey">The API key the fake accepts.</param>
    /// <param name="now">The moment the fake registers a domain at.</param>
    public FakeRealtimeRegisterServer(string customer, string apiKey, DateTimeOffset now)
    {
        _customer = customer;
        _authorization = "ApiKey " + apiKey;
        _now = now;
    }

    /// <summary>Gets every request received, in order.</summary>
    public List<RecordedRequest> Requests { get; } = [];

    /// <summary>Gets the contacts of the customer, by handle, as the bodies that created them.</summary>
    public Dictionary<string, JsonObject> Contacts { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the names registered elsewhere: not available, and refused as an existing object.</summary>
    public HashSet<string> TakenNames { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the top level domains the fake refuses as unsupported.</summary>
    public HashSet<string> UnsupportedTlds { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets or sets the authorization code the fake accepts for a transfer.</summary>
    public string TransferCode { get; set; } = "Transfer-Code-1";

    /// <summary>Gets or sets a value indicating whether every order is refused for lack of credit.</summary>
    public bool OutOfCredit { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a registration is accepted (202) instead of completed (201).
    /// </summary>
    public bool RegistrationRunsOn { get; set; }

    /// <summary>
    /// Gets or sets a function that may answer a request itself; it returns null to let the fake answer.
    /// </summary>
    public Func<RecordedRequest, HttpResponseMessage?>? Interceptor { get; set; }

    /// <summary>
    /// Gets or sets a test that picks the requests whose answer is lost: the fake applies the request and then answers
    /// with a server error, as a network that drops the answer would.
    /// </summary>
    public Func<RecordedRequest, bool>? LoseAnswerWhen { get; set; }

    /// <summary>Gets the requests that change something (everything but GET), in order.</summary>
    public IReadOnlyList<RecordedRequest> Changes =>
        Requests.Where(request => request.Method != HttpMethod.Get).ToList();

    /// <summary>Puts a domain in the account.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="domain">The domain.</param>
    public void AddDomain(string name, FakeDomain domain)
    {
        _domains[name] = domain;
    }

    /// <summary>Gets a domain of the account.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The domain.</returns>
    public FakeDomain DomainOf(string name)
    {
        return _domains[name];
    }

    /// <summary>Tells whether the account holds a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>True when it does.</returns>
    public bool Holds(string name)
    {
        return _domains.ContainsKey(name);
    }

    /// <summary>Puts a transfer of a domain in the fake.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="transfer">The transfer.</param>
    public void AddTransfer(string name, FakeTransfer transfer)
    {
        _transfers[name] = transfer;
    }

    /// <summary>Gets the most recent transfer of a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The transfer, or null.</returns>
    public FakeTransfer? TransferOf(string name)
    {
        return _transfers.GetValueOrDefault(name);
    }

    /// <summary>Counts the requests with one method and one path.</summary>
    /// <param name="method">The method.</param>
    /// <param name="path">The path without the query.</param>
    /// <returns>The count.</returns>
    public int Count(HttpMethod method, string path)
    {
        return Requests.Count(request => request.Method == method && request.Path == path);
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var recorded = await RecordedRequest.ReadAsync(request, cancellationToken);
        Requests.Add(recorded);

        // A real handler tells the response which request it answers.
        var response = Answer(recorded);
        response.RequestMessage ??= request;
        return response;
    }

    /// <summary>Builds an error answer in the shape the plugin expects: a type and a message.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="type">The error type, one the error page lists.</param>
    /// <returns>The response.</returns>
    public static HttpResponseMessage Error(HttpStatusCode status, string type)
    {
        return Json(status, new JsonObject { ["type"] = type, ["message"] = MessageMarker });
    }

    /// <summary>Builds a JSON answer.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="value">The value to write.</param>
    /// <returns>The response.</returns>
    public static HttpResponseMessage Json(HttpStatusCode status, JsonNode value)
    {
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(value.ToJsonString(), Encoding.UTF8, "application/json"),
        };
    }

    /// <summary>Answers a request the way the fake does, or the way a test scripted.</summary>
    /// <param name="request">The request as recorded.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage Answer(RecordedRequest request)
    {
        if (Interceptor?.Invoke(request) is { } scripted)
        {
            return scripted;
        }

        if (request.Authorization != _authorization)
        {
            return Error(HttpStatusCode.Unauthorized, "AuthenticationError");
        }

        var answer = Route(request);
        return LoseAnswerWhen?.Invoke(request) == true
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            : answer;
    }

    /// <summary>Finds the endpoint of a request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage Route(RecordedRequest request)
    {
        var parts = request.Path.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString)
            .ToArray();
        return parts switch
        {
            ["v2", "customers", var customer, "credit"] when request.Method == HttpMethod.Get => Credit(customer),
            ["v2", "customers", var customer, "contacts", var handle] => Contact(request, customer, handle),
            ["v2", "processes", var id] when request.Method == HttpMethod.Delete => CancelProcess(id),
            ["v2", "domains", var name] when request.Method == HttpMethod.Get => GetDomain(name),
            ["v2", "domains", var name] when request.Method == HttpMethod.Post => Register(request, name),
            ["v2", "domains", var name, "check"] => Check(name),
            ["v2", "domains", var name, "transfer"] when request.Method == HttpMethod.Get => GetTransfer(name),
            ["v2", "domains", var name, "transfer"] => Transfer(request, name),
            ["v2", "domains", var name, "renew"] => Renew(request, name),
            ["v2", "domains", var name, "update"] => Update(request, name),
            ["v2", "domains", var name, "zone"] => GetZone(name),
            ["v2", "domains", var name, "zone", "update"] => UpdateZone(request, name),
            _ => Error(HttpStatusCode.NotFound, "ObjectDoesNotExist"),
        };
    }

    /// <summary>Answers the credit of a customer.</summary>
    /// <param name="customer">The customer of the address.</param>
    /// <returns>The credit, or a refusal for another customer.</returns>
    private HttpResponseMessage Credit(string customer)
    {
        if (customer != _customer)
        {
            return Error(HttpStatusCode.Forbidden, "AuthorizationError");
        }

        var account = new JsonObject
        {
            ["currency"] = "EUR",
            ["balance"] = 100000,
            ["reservation"] = 0,
            ["locked"] = 0,
        };
        return Json(HttpStatusCode.OK, new JsonObject { ["accounts"] = new JsonArray(account) });
    }

    /// <summary>Creates or reads a contact.</summary>
    /// <param name="request">The request.</param>
    /// <param name="customer">The customer of the address.</param>
    /// <param name="handle">The handle.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage Contact(RecordedRequest request, string customer, string handle)
    {
        if (customer != _customer)
        {
            return Error(HttpStatusCode.Forbidden, "AuthorizationError");
        }

        if (request.Method == HttpMethod.Get)
        {
            return Contacts.TryGetValue(handle, out var held)
                ? Json(HttpStatusCode.OK, held.DeepClone())
                : Error(HttpStatusCode.NotFound, "ObjectDoesNotExist");
        }

        if (Contacts.ContainsKey(handle))
        {
            return Error(HttpStatusCode.BadRequest, "ObjectExists");
        }

        Contacts[handle] = Body(request);
        return new HttpResponseMessage(HttpStatusCode.Created);
    }

    /// <summary>Answers the availability check.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The availability, or a refusal for an unsupported top level domain.</returns>
    private HttpResponseMessage Check(string name)
    {
        if (UnsupportedTlds.Contains(name[(name.IndexOf('.') + 1)..]))
        {
            return Error(HttpStatusCode.BadRequest, "UnsupportedTld");
        }

        var available = !_domains.ContainsKey(name) && !TakenNames.Contains(name);
        return Json(HttpStatusCode.OK, new JsonObject { ["available"] = available, ["premium"] = false });
    }

    /// <summary>Answers the details of a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The details, or not found.</returns>
    private HttpResponseMessage GetDomain(string name)
    {
        if (!_domains.TryGetValue(name, out var domain))
        {
            return Error(HttpStatusCode.NotFound, "ObjectDoesNotExist");
        }

        var details = new JsonObject
        {
            ["domainName"] = name,
            ["registry"] = "example-registry",
            ["customer"] = _customer,
            ["registrant"] = domain.Registrant,
            ["privacyProtect"] = domain.Privacy,
            ["status"] = new JsonArray(domain.Statuses.Select(status => (JsonNode?)status).ToArray()),
            ["autoRenew"] = domain.AutoRenew,
            ["autoRenewPeriod"] = 12,
            ["ns"] = new JsonArray(domain.Nameservers.Select(server => (JsonNode?)server).ToArray()),
            ["createdDate"] = "2020-08-30T01:02:03Z",
            ["expiryDate"] = Stamp(domain.Expires),
            ["premium"] = false,
            ["contacts"] = new JsonArray(domain.Contacts
                .Select(pair => (JsonNode?)new JsonObject { ["role"] = pair.Key, ["handle"] = pair.Value })
                .ToArray()),
        };
        if (domain.AuthCode is not null)
        {
            details["authcode"] = domain.AuthCode;
        }

        return Json(HttpStatusCode.OK, details);
    }

    /// <summary>Registers a domain.</summary>
    /// <param name="request">The request.</param>
    /// <param name="name">The domain name.</param>
    /// <returns>201 or 202 with the domain, or a refusal.</returns>
    private HttpResponseMessage Register(RecordedRequest request, string name)
    {
        if (_domains.ContainsKey(name) || TakenNames.Contains(name))
        {
            return Error(HttpStatusCode.BadRequest, "ObjectExists");
        }

        if (OutOfCredit)
        {
            return Error(HttpStatusCode.BadRequest, "InsufficientCreditException");
        }

        var body = Body(request);
        if (Refusal(body) is { } refusal)
        {
            return refusal;
        }

        var domain = new FakeDomain
        {
            Registrant = Text(body, "registrant"),
            AutoRenew = body["autoRenew"]?.GetValue<bool>() == true,
            Privacy = body["privacyProtect"]?.GetValue<bool>() == true,
            Nameservers = Strings(body["ns"]),
            Statuses = RegistrationRunsOn ? ["PENDING_VALIDATION"] : ["OK"],
            Expires = _now.AddMonths(body["period"]?.GetValue<int>() ?? 12),
        };
        ApplyContacts(domain, body);
        _domains[name] = domain;
        var answer = new JsonObject
        {
            ["domainName"] = name,
            ["status"] = new JsonArray(domain.Statuses.Select(status => (JsonNode?)status).ToArray()),
        };
        if (!RegistrationRunsOn)
        {
            answer["expiryDate"] = Stamp(domain.Expires);
        }

        return Json(RegistrationRunsOn ? HttpStatusCode.Accepted : HttpStatusCode.Created, answer);
    }

    /// <summary>Starts an incoming transfer.</summary>
    /// <param name="request">The request.</param>
    /// <param name="name">The domain name.</param>
    /// <returns>202 with the transfer, or a refusal.</returns>
    private HttpResponseMessage Transfer(RecordedRequest request, string name)
    {
        if (_domains.ContainsKey(name))
        {
            return Error(HttpStatusCode.BadRequest, "ObjectExists");
        }

        if (OutOfCredit)
        {
            return Error(HttpStatusCode.BadRequest, "InsufficientCreditException");
        }

        var body = Body(request);
        if (Refusal(body) is { } refusal)
        {
            return refusal;
        }

        if (Text(body, "authcode") != TransferCode)
        {
            return Error(HttpStatusCode.BadRequest, "AuthCodeInvalidError");
        }

        var transfer = new FakeTransfer { ProcessId = _nextProcess++ };
        _transfers[name] = transfer;
        return Json(HttpStatusCode.Accepted, TransferBody(name, transfer));
    }

    /// <summary>Answers the most recent transfer of a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The transfer, or not found.</returns>
    private HttpResponseMessage GetTransfer(string name)
    {
        return _transfers.TryGetValue(name, out var transfer)
            ? Json(HttpStatusCode.OK, TransferBody(name, transfer))
            : Error(HttpStatusCode.NotFound, "ObjectDoesNotExist");
    }

    /// <summary>Cancels the process of a transfer that is still running.</summary>
    /// <param name="id">The process id of the address.</param>
    /// <returns>200, or a refusal for a process that cannot be cancelled.</returns>
    private HttpResponseMessage CancelProcess(string id)
    {
        var transfer = _transfers.Values.FirstOrDefault(
            held => held.ProcessId.ToString(CultureInfo.InvariantCulture) == id);
        if (transfer is null)
        {
            return Error(HttpStatusCode.NotFound, "ObjectDoesNotExist");
        }

        if (transfer.Status != "pending")
        {
            return Error(HttpStatusCode.BadRequest, "ObjectStatusProhibitsOperation");
        }

        transfer.Status = "cancelled";
        return new HttpResponseMessage(HttpStatusCode.OK);
    }

    /// <summary>
    /// Renews a domain; an expiry in the body that is not the current one is refused, as a retry guard.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="name">The domain name.</param>
    /// <returns>200 with the new expiry, or a refusal.</returns>
    private HttpResponseMessage Renew(RecordedRequest request, string name)
    {
        if (!_domains.TryGetValue(name, out var domain))
        {
            return Error(HttpStatusCode.NotFound, "ObjectDoesNotExist");
        }

        var body = Body(request);
        var guard = body["expiryDate"]?.GetValue<string>();
        if (guard is not null && DateTimeOffset.Parse(guard, CultureInfo.InvariantCulture) != domain.Expires)
        {
            return Error(HttpStatusCode.BadRequest, "ValidationError");
        }

        domain.Expires = domain.Expires.AddMonths(body["period"]?.GetValue<int>() ?? 12);
        return Json(
            HttpStatusCode.OK,
            new JsonObject { ["domainName"] = name, ["expiryDate"] = Stamp(domain.Expires) });
    }

    /// <summary>Applies a domain update.</summary>
    /// <param name="request">The request.</param>
    /// <param name="name">The domain name.</param>
    /// <returns>200, or a refusal.</returns>
    private HttpResponseMessage Update(RecordedRequest request, string name)
    {
        if (!_domains.TryGetValue(name, out var domain))
        {
            return Error(HttpStatusCode.NotFound, "ObjectDoesNotExist");
        }

        var body = Body(request);
        if (body["registrant"] is not null && Refusal(body) is { } refusal)
        {
            return refusal;
        }

        if (body["ns"] is { } ns)
        {
            domain.Nameservers = Strings(ns);
        }

        if (body["autoRenew"] is { } autoRenew)
        {
            domain.AutoRenew = autoRenew.GetValue<bool>();
        }

        if (body["privacyProtect"] is { } privacy)
        {
            domain.Privacy = privacy.GetValue<bool>();
        }

        if (body["status"] is { } status)
        {
            domain.Statuses = Strings(status);
        }

        if (body["registrant"] is not null)
        {
            domain.Registrant = Text(body, "registrant");
            ApplyContacts(domain, body);
        }

        return new HttpResponseMessage(HttpStatusCode.OK);
    }

    /// <summary>Answers the zone of a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The zone, or not found when the domain has none.</returns>
    private HttpResponseMessage GetZone(string name)
    {
        if (!_domains.TryGetValue(name, out var domain) || domain.Zone is null)
        {
            return Error(HttpStatusCode.NotFound, "ObjectDoesNotExist");
        }

        var records = domain.Zone.Select(record =>
        {
            var node = new JsonObject
            {
                ["name"] = record.Name,
                ["type"] = record.Type,
                ["content"] = record.Content,
            };
            if (record.Ttl is { } ttl)
            {
                node["ttl"] = ttl;
            }

            if (record.Prio is { } prio)
            {
                node["prio"] = prio;
            }

            return (JsonNode?)node;
        });
        var zone = new JsonObject
        {
            ["id"] = 1111111,
            ["service"] = "BASIC",
            ["dnssec"] = false,
            ["defaultRecords"] = new JsonArray(
                new JsonObject { ["name"] = name, ["type"] = "NS", ["content"] = "ns1.example.net", ["ttl"] = 3600 }),
            ["records"] = new JsonArray(records.ToArray()),
        };
        return Json(HttpStatusCode.OK, zone);
    }

    /// <summary>Replaces the records of the zone of a domain.</summary>
    /// <param name="request">The request.</param>
    /// <param name="name">The domain name.</param>
    /// <returns>200, or not found when the domain has no zone.</returns>
    private HttpResponseMessage UpdateZone(RecordedRequest request, string name)
    {
        if (!_domains.TryGetValue(name, out var domain) || domain.Zone is null)
        {
            return Error(HttpStatusCode.NotFound, "ObjectDoesNotExist");
        }

        var records = Body(request)["records"]?.AsArray() ?? [];
        domain.Zone = records.OfType<JsonNode>()
            .Select(record => new FakeRecord(
                Text(record, "name"),
                Text(record, "type"),
                Text(record, "content"),
                record["ttl"]?.GetValue<int>(),
                record["prio"]?.GetValue<int>()))
            .ToList();
        return new HttpResponseMessage(HttpStatusCode.OK);
    }

    /// <summary>Checks that an order names this customer and contacts that exist.</summary>
    /// <param name="body">The body of the order.</param>
    /// <returns>A refusal, or null when the order may go on.</returns>
    private HttpResponseMessage? Refusal(JsonObject body)
    {
        if (body["customer"] is { } customer && customer.GetValue<string>() != _customer)
        {
            return Error(HttpStatusCode.Forbidden, "AuthorizationError");
        }

        var handles = new List<string> { Text(body, "registrant") };
        handles.AddRange((body["contacts"]?.AsArray() ?? []).OfType<JsonNode>().Select(node => Text(node, "handle")));
        return handles.All(Contacts.ContainsKey) ? null : Error(HttpStatusCode.BadRequest, "ObjectDoesNotExist");
    }

    /// <summary>Takes the contacts of the roles from a body into a domain.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="body">The body.</param>
    private static void ApplyContacts(FakeDomain domain, JsonObject body)
    {
        domain.Contacts.Clear();
        foreach (var contact in (body["contacts"]?.AsArray() ?? []).OfType<JsonNode>())
        {
            domain.Contacts[Text(contact, "role")] = Text(contact, "handle");
        }
    }

    /// <summary>Builds the body of a transfer answer.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="transfer">The transfer.</param>
    /// <returns>The body.</returns>
    private static JsonObject TransferBody(string name, FakeTransfer transfer)
    {
        return new JsonObject
        {
            ["domainName"] = name,
            ["status"] = transfer.Status,
            ["requestedDate"] = "2026-11-12T10:00:00Z",
            ["type"] = transfer.Type,
            ["processId"] = transfer.ProcessId,
        };
    }

    /// <summary>Reads the JSON body of a request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The body as an object.</returns>
    /// <exception cref="InvalidOperationException">The body is not a JSON object.</exception>
    private static JsonObject Body(RecordedRequest request)
    {
        return JsonNode.Parse(request.Body)?.AsObject()
            ?? throw new InvalidOperationException("The body is not a JSON object.");
    }

    /// <summary>Reads a text member.</summary>
    /// <param name="node">The object.</param>
    /// <param name="name">The member.</param>
    /// <returns>The text, or an empty text when it is missing.</returns>
    private static string Text(JsonNode node, string name)
    {
        return node[name]?.GetValue<string>() ?? string.Empty;
    }

    /// <summary>Reads a list of texts.</summary>
    /// <param name="node">The list, or null.</param>
    /// <returns>The texts.</returns>
    private static List<string> Strings(JsonNode? node)
    {
        return (node?.AsArray() ?? []).Select(item => item?.GetValue<string>() ?? string.Empty).ToList();
    }

    /// <summary>Writes a moment as the API writes a timestamp.</summary>
    /// <param name="moment">The moment.</param>
    /// <returns>The text, in UTC.</returns>
    private static string Stamp(DateTimeOffset moment)
    {
        return moment.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    }
}
