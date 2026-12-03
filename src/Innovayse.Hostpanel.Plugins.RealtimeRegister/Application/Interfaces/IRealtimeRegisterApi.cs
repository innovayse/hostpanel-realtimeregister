using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Application.Interfaces;

/// <summary>
/// The calls the plugin makes to Realtime Register's REST API v2. A refusal the API gives is a failure in the reply; an
/// answer the plugin cannot trust, rate limiting, a server error, a missed deadline and a transport failure throw
/// (<see cref="RealtimeRegisterUnavailableException"/> or <see cref="RealtimeRegisterUnexpectedReplyException"/>), so
/// the result is never guessed.
/// </summary>
internal interface IRealtimeRegisterApi
{
    /// <summary>Reads one domain of the account (<c>GET /v2/domains/{domainName}</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The domain, or not found when the account does not hold it, or the refusal.</returns>
    Task<RealtimeRegisterReply<RealtimeRegisterDomainInfo>> GetDomainAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        CancellationToken ct);

    /// <summary>Asks whether a domain can be registered (<c>GET /v2/domains/{domainName}/check</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The availability with the premium price when there is one, or the refusal.</returns>
    Task<RealtimeRegisterReply<RegistrarAvailability>> CheckAvailabilityAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        CancellationToken ct);

    /// <summary>
    /// Creates a contact under the customer (<c>POST /v2/customers/{customer}/contacts/{handle}</c>).
    /// </summary>
    /// <param name="connection">The account.</param>
    /// <param name="contact">The contact; its handle is derived from its fields.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal; a contact that already exists is refused as an existing object.</returns>
    Task<RealtimeRegisterReply> CreateContactAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterContact contact,
        CancellationToken ct);

    /// <summary>Reads a contact of the customer (<c>GET /v2/customers/{customer}/contacts/{handle}</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="handle">The handle, which the domain details named.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The contact, not found, or the refusal.</returns>
    Task<RealtimeRegisterReply<RealtimeRegisterContact>> GetContactAsync(
        RealtimeRegisterConnection connection,
        string handle,
        CancellationToken ct);

    /// <summary>Registers a domain (<c>POST /v2/domains/{domainName}</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="registration">The registration.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The accepted order, or the refusal. A refusal means nothing was bought.</returns>
    Task<RealtimeRegisterReply<RealtimeRegisterOrderResult>> RegisterAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterRegistration registration,
        CancellationToken ct);

    /// <summary>Reads the most recent transfer of a domain (<c>GET /v2/domains/{domainName}/transfer</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The transfer, not found when there is none, or the refusal.</returns>
    Task<RealtimeRegisterReply<RealtimeRegisterTransferInfo>> GetTransferAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        CancellationToken ct);

    /// <summary>Starts an incoming transfer (<c>POST /v2/domains/{domainName}/transfer</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="transfer">The transfer.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The accepted order, or the refusal. A refusal means nothing was bought.</returns>
    Task<RealtimeRegisterReply<RealtimeRegisterOrderResult>> TransferAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterTransfer transfer,
        CancellationToken ct);

    /// <summary>Renews a domain (<c>POST /v2/domains/{domainName}/renew</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="months">The period, in months.</param>
    /// <param name="currentExpiry">
    /// The expiry the domain has before the renewal, sent as <c>expiryDate</c>, which the API documents as the guard
    /// against renewing twice when a request is retried; null when the plugin knows none.
    /// </param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The accepted order with the new expiry, or the refusal.</returns>
    Task<RealtimeRegisterReply<RealtimeRegisterOrderResult>> RenewAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        int months,
        DateTimeOffset? currentExpiry,
        CancellationToken ct);

    /// <summary>Changes a domain (<c>POST /v2/domains/{domainName}/update</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="change">The change; null members are left out.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<RealtimeRegisterReply> UpdateDomainAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        RealtimeRegisterDomainChange change,
        CancellationToken ct);

    /// <summary>Reads the records of the zone of a domain (<c>GET /v2/domains/{domainName}/zone</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every record of the zone, not found when there is no zone, or the refusal.</returns>
    Task<RealtimeRegisterReply<IReadOnlyList<RealtimeRegisterZoneRecord>>> GetZoneRecordsAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        CancellationToken ct);

    /// <summary>
    /// Writes the record list of the zone of a domain (<c>POST /v2/domains/{domainName}/zone/update</c>).
    /// </summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="records">The complete record list the zone should have.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<RealtimeRegisterReply> UpdateZoneRecordsAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        IReadOnlyList<RealtimeRegisterZoneRecord> records,
        CancellationToken ct);

    /// <summary>Cancels a process (<c>DELETE /v2/processes/{processId}</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="processId">The id of the process.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<RealtimeRegisterReply> CancelProcessAsync(
        RealtimeRegisterConnection connection,
        long processId,
        CancellationToken ct);

    /// <summary>
    /// Reads the credit of the customer to prove the key works (<c>GET /v2/customers/{customer}/credit</c>).
    /// </summary>
    /// <param name="connection">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<RealtimeRegisterReply> ProbeAsync(RealtimeRegisterConnection connection, CancellationToken ct);
}
