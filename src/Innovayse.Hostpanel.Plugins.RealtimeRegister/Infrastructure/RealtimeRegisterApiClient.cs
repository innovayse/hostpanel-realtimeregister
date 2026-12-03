using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Mapping;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Wire;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure;

/// <summary>
/// Realtime Register's REST API v2 over the host's transport. It builds each call from the plugin's own types, sends it
/// through <see cref="RealtimeRegisterHttp"/> and turns the answer into a reply: a refusal the API gives is a failure
/// in
/// the reply, and an answer the plugin cannot trust throws.
/// </summary>
/// <remarks>
/// An order counts only when the API answers it with a success status and the documented body. Logs carry the operation
/// name, the HTTP status and the error type only: the request address, the message of the error and the body can echo
/// a domain, a contact or an authorization code.
/// </remarks>
internal sealed class RealtimeRegisterApiClient : IRealtimeRegisterApi
{
    /// <summary>Sends the calls.</summary>
    private readonly RealtimeRegisterHttp _http;

    /// <summary>Where a refusal is recorded.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterApiClient"/> class.</summary>
    /// <param name="http">Sends the calls.</param>
    /// <param name="logger">Where a refusal is recorded.</param>
    public RealtimeRegisterApiClient(RealtimeRegisterHttp http, ILogger logger)
    {
        _http = http;
        _logger = logger;
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply<RealtimeRegisterDomainInfo>> GetDomainAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        CancellationToken ct)
    {
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.GetDomain,
            HttpMethod.Get,
            RealtimeRegisterPaths.Domain(domain.Name),
            NotFoundIsAbsence: true);
        return QueryAsync(
            connection,
            call,
            reply => RealtimeRegisterDomainReader.Read(
                domain,
                RealtimeRegisterJson.Read<RealtimeRegisterDomainWire>(call.Operation, reply.Body)),
            ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply<RegistrarAvailability>> CheckAvailabilityAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        CancellationToken ct)
    {
        var path = RealtimeRegisterPaths.WithFlag(
            RealtimeRegisterPaths.Check(domain.Name),
            RealtimeRegisterQueryKeys.RenewPrice);
        var call = new RealtimeRegisterCall(RealtimeRegisterOperations.CheckAvailability, HttpMethod.Get, path);
        return QueryAsync(connection, call, reply => ReadAvailability(call.Operation, reply.Body), ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply> CreateContactAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterContact contact,
        CancellationToken ct)
    {
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.CreateContact,
            HttpMethod.Post,
            RealtimeRegisterPaths.Contact(connection.Customer, contact.Handle),
            RealtimeRegisterJson.Write(RealtimeRegisterContactMapper.ToWire(contact)));
        return ChangeAsync(connection, call, ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply<RealtimeRegisterContact>> GetContactAsync(
        RealtimeRegisterConnection connection,
        string handle,
        CancellationToken ct)
    {
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.GetContact,
            HttpMethod.Get,
            RealtimeRegisterPaths.Contact(connection.Customer, handle),
            NotFoundIsAbsence: true);
        return QueryAsync(
            connection,
            call,
            reply => RealtimeRegisterContactMapper.FromWire(
                call.Operation,
                RealtimeRegisterJson.Read<RealtimeRegisterContactWire>(call.Operation, reply.Body)),
            ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply<RealtimeRegisterOrderResult>> RegisterAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterRegistration registration,
        CancellationToken ct)
    {
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.Register,
            HttpMethod.Post,
            RealtimeRegisterPaths.Domain(registration.Domain.Name),
            RealtimeRegisterJson.Write(RealtimeRegisterBodyMapper.Create(connection.Customer, registration)));

        // The API answers 201 Created for a registration it completed and 202 Accepted for one that runs on.
        return QueryAsync(
            connection,
            call,
            reply => ReadOrder(call.Operation, reply, reply.Status == HttpStatusCode.Created),
            ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply<RealtimeRegisterTransferInfo>> GetTransferAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        CancellationToken ct)
    {
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.GetTransfer,
            HttpMethod.Get,
            RealtimeRegisterPaths.Transfer(domain.Name),
            NotFoundIsAbsence: true);
        return QueryAsync(
            connection,
            call,
            reply => RealtimeRegisterDomainReader.ReadTransfer(
                call.Operation,
                RealtimeRegisterJson.Read<RealtimeRegisterTransferStatusWire>(call.Operation, reply.Body)),
            ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply<RealtimeRegisterOrderResult>> TransferAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterTransfer transfer,
        CancellationToken ct)
    {
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.Transfer,
            HttpMethod.Post,
            RealtimeRegisterPaths.Transfer(transfer.Domain.Name),
            RealtimeRegisterJson.Write(RealtimeRegisterBodyMapper.Transfer(connection.Customer, transfer)));
        return QueryAsync(connection, call, reply => ReadTransferOrder(call.Operation, reply), ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply<RealtimeRegisterOrderResult>> RenewAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        int months,
        DateTimeOffset? currentExpiry,
        CancellationToken ct)
    {
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.Renew,
            HttpMethod.Post,
            RealtimeRegisterPaths.Renew(domain.Name),
            RealtimeRegisterJson.Write(new RealtimeRegisterRenewWire(months, currentExpiry?.ToUniversalTime())));
        return QueryAsync(connection, call, reply => ReadOrder(call.Operation, reply, true), ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply> UpdateDomainAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        RealtimeRegisterDomainChange change,
        CancellationToken ct)
    {
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.UpdateDomain,
            HttpMethod.Post,
            RealtimeRegisterPaths.Update(domain.Name),
            RealtimeRegisterJson.Write(RealtimeRegisterBodyMapper.Update(change)));
        return ChangeAsync(connection, call, ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply<IReadOnlyList<RealtimeRegisterZoneRecord>>> GetZoneRecordsAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        CancellationToken ct)
    {
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.GetZone,
            HttpMethod.Get,
            RealtimeRegisterPaths.Zone(domain.Name),
            NotFoundIsAbsence: true);
        return QueryAsync(connection, call, reply => ReadZone(call.Operation, reply.Body), ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply> UpdateZoneRecordsAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        IReadOnlyList<RealtimeRegisterZoneRecord> records,
        CancellationToken ct)
    {
        var body = new RealtimeRegisterZoneUpdateWire(records.Select(RealtimeRegisterRecordMapper.ToWire).ToList());
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.UpdateZone,
            HttpMethod.Post,
            RealtimeRegisterPaths.ZoneUpdate(domain.Name),
            RealtimeRegisterJson.Write(body));
        return ChangeAsync(connection, call, ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply> CancelProcessAsync(
        RealtimeRegisterConnection connection,
        long processId,
        CancellationToken ct)
    {
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.CancelProcess,
            HttpMethod.Delete,
            RealtimeRegisterPaths.Process(processId));
        return ChangeAsync(connection, call, ct);
    }

    /// <inheritdoc/>
    public Task<RealtimeRegisterReply> ProbeAsync(RealtimeRegisterConnection connection, CancellationToken ct)
    {
        var call = new RealtimeRegisterCall(
            RealtimeRegisterOperations.GetCredit,
            HttpMethod.Get,
            RealtimeRegisterPaths.Credit(connection.Customer),
            NotFoundIsAbsence: true);
        return ChangeAsync(connection, call, ct);
    }

    /// <summary>Reads the answer to an availability check.</summary>
    /// <param name="operation">The name of the operation.</param>
    /// <param name="body">The body of the answer.</param>
    /// <returns>
    /// The availability; an available premium name carries its prices, converted from cents. The API documents a
    /// reason for an unavailable name only as free text, so the reason is left unsaid.
    /// </returns>
    /// <exception cref="RealtimeRegisterUnexpectedReplyException">The body has no availability flag.</exception>
    private static RegistrarAvailability ReadAvailability(string operation, string body)
    {
        var wire = RealtimeRegisterJson.Read<RealtimeRegisterAvailabilityWire>(operation, body);
        if (wire.Available is not { } available)
        {
            throw new RealtimeRegisterUnexpectedReplyException(operation, "the answer has no availability flag");
        }

        if (!available || wire.Premium != true || wire.Price is not { } price || wire.Currency is not { } currency)
        {
            return new RegistrarAvailability(available);
        }

        var renew = wire.RenewPrice is { } cents ? RealtimeRegisterMoney.FromCents(cents) : (decimal?)null;
        return new RegistrarAvailability(true)
        {
            Reason = RegistrarAvailabilityReason.Premium,
            PremiumPrice = new RegistrarPremiumPrice(currency, RealtimeRegisterMoney.FromCents(price), renew),
        };
    }

    /// <summary>Reads the answer to a registration or a renewal.</summary>
    /// <param name="operation">The name of the operation.</param>
    /// <param name="reply">The answer.</param>
    /// <param name="completed">Whether the status says the order is done.</param>
    /// <returns>The order.</returns>
    /// <exception cref="RealtimeRegisterUnexpectedReplyException">The body is not the documented order.</exception>
    private static RealtimeRegisterOrderResult ReadOrder(
        string operation,
        RealtimeRegisterHttpReply reply,
        bool completed)
    {
        var wire = RealtimeRegisterJson.Read<RealtimeRegisterOrderWire>(operation, reply.Body);
        return wire.DomainName is null
            ? throw new RealtimeRegisterUnexpectedReplyException(operation, "the answer names no domain")
            : new RealtimeRegisterOrderResult(completed && reply.Status != HttpStatusCode.Accepted, wire.ExpiryDate);
    }

    /// <summary>Reads the answer to an incoming transfer.</summary>
    /// <param name="operation">The name of the operation.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The order: done only when the API answered 200 with a completed transfer.</returns>
    /// <exception cref="RealtimeRegisterUnexpectedReplyException">The body is not the documented transfer.</exception>
    private static RealtimeRegisterOrderResult ReadTransferOrder(string operation, RealtimeRegisterHttpReply reply)
    {
        var wire = RealtimeRegisterJson.Read<RealtimeRegisterTransferStatusWire>(operation, reply.Body);
        if (wire.DomainName is null)
        {
            throw new RealtimeRegisterUnexpectedReplyException(operation, "the answer names no domain");
        }

        var completed = reply.Status == HttpStatusCode.OK
            && RealtimeRegisterStatusWords.TransferStateOf(wire.Status) == RealtimeRegisterTransferState.Completed;
        return new RealtimeRegisterOrderResult(completed, wire.ExpiryDate);
    }

    /// <summary>Reads the records of a zone.</summary>
    /// <param name="operation">The name of the operation.</param>
    /// <param name="body">The body of the answer.</param>
    /// <returns>Every record of the zone, of any type; an empty list when it has none.</returns>
    /// <exception cref="RealtimeRegisterUnexpectedReplyException">
    /// The body is not a zone, or a record misses a member.
    /// </exception>
    private static IReadOnlyList<RealtimeRegisterZoneRecord> ReadZone(string operation, string body)
    {
        return (RealtimeRegisterJson.Read<RealtimeRegisterZoneWire>(operation, body).Records ?? [])
            .Select(record => record ?? throw new RealtimeRegisterUnexpectedReplyException(
                operation,
                "the answer has an empty record"))
            .Select(record => RealtimeRegisterRecordMapper.FromWire(operation, record))
            .ToList();
    }

    /// <summary>Runs a call that reads something.</summary>
    /// <typeparam name="T">What the call reads.</typeparam>
    /// <param name="connection">The account.</param>
    /// <param name="call">The call.</param>
    /// <param name="read">Reads the value out of a successful answer.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The value, or the refusal.</returns>
    /// <exception cref="RealtimeRegisterUnavailableException">The API did not give a usable answer.</exception>
    /// <exception cref="RealtimeRegisterUnexpectedReplyException">
    /// The answer is not what the API documents, or the refusal is not one the plugin can act on.
    /// </exception>
    private async Task<RealtimeRegisterReply<T>> QueryAsync<T>(
        RealtimeRegisterConnection connection,
        RealtimeRegisterCall call,
        Func<RealtimeRegisterHttpReply, T> read,
        CancellationToken ct)
        where T : class
    {
        var reply = await _http.SendAsync(connection, call, ct);
        return reply.IsSuccess
            ? RealtimeRegisterReply<T>.Answered(read(reply))
            : RealtimeRegisterReply<T>.Refused(FailureOf(call, reply));
    }

    /// <summary>Runs a call that changes something and answers nothing the plugin reads.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    /// <exception cref="RealtimeRegisterUnavailableException">The API did not give a usable answer.</exception>
    /// <exception cref="RealtimeRegisterUnexpectedReplyException">
    /// The refusal is not one the plugin can act on.
    /// </exception>
    private async Task<RealtimeRegisterReply> ChangeAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterCall call,
        CancellationToken ct)
    {
        var reply = await _http.SendAsync(connection, call, ct);
        return reply.IsSuccess
            ? RealtimeRegisterReply.Accepted
            : RealtimeRegisterReply.Refused(FailureOf(call, reply));
    }

    /// <summary>Decides why the API refused a call, and records the refusal.</summary>
    /// <param name="call">The call.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The failure.</returns>
    /// <exception cref="RealtimeRegisterUnexpectedReplyException">
    /// The refusal is not one the plugin can act on.
    /// </exception>
    private RealtimeRegisterFailure FailureOf(RealtimeRegisterCall call, RealtimeRegisterHttpReply reply)
    {
        var error = RealtimeRegisterErrorReader.Read(reply.Status, reply.Body);
        var failure = RealtimeRegisterFailures.Classify(error, call.NotFoundIsAbsence);
        if (failure is not (RealtimeRegisterFailure.NotFound or RealtimeRegisterFailure.ObjectExists))
        {
            _logger.LogWarning(
                "Realtime Register refused {Operation} with HTTP {Status} and type {Type}.",
                call.Operation,
                (int)reply.Status,
                error.Type ?? "none");
        }

        return failure
            ?? throw new RealtimeRegisterUnexpectedReplyException(
                call.Operation,
                "the refusal is not one the API documents");
    }
}
