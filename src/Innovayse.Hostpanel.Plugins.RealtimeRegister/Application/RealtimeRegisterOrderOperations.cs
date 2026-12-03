using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;

/// <summary>
/// The operations that sell a domain: availability, registration, transfer in, renewal, the check on an order that is
/// still being worked on, and the cancel of a transfer. The API has no idempotency key, so every order reads what the
/// account holds first, and a repeat after a lost answer never buys the same thing twice.
/// </summary>
internal sealed class RealtimeRegisterOrderOperations
{
    /// <summary>The calls to Realtime Register.</summary>
    private readonly IRealtimeRegisterApi _api;

    /// <summary>Reads what the account holds before an operation changes it.</summary>
    private readonly RealtimeRegisterDomainLoader _loader;

    /// <summary>Creates the contacts an order points at.</summary>
    private readonly RealtimeRegisterContactProvisioner _contacts;

    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterOrderOperations"/> class.</summary>
    /// <param name="api">The calls to Realtime Register.</param>
    /// <param name="loader">Reads what the account holds before an operation changes it.</param>
    /// <param name="contacts">Creates the contacts an order points at.</param>
    public RealtimeRegisterOrderOperations(
        IRealtimeRegisterApi api,
        RealtimeRegisterDomainLoader loader,
        RealtimeRegisterContactProvisioner contacts)
    {
        _api = api;
        _loader = loader;
        _contacts = contacts;
    }

    /// <summary>Checks whether a domain name can be registered now.</summary>
    /// <param name="context">The account and the name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The availability with the premium price when there is one, or a refusal; a name that cannot be a domain is not
    /// available to register, and a top level domain the API does not support is refused as such.
    /// </returns>
    public async Task<ValueResult<RegistrarAvailability, RegistrarRefusalReason>> CheckAvailabilityAsync(
        RegistrarAvailabilityContext context,
        CancellationToken ct)
    {
        if (RealtimeRegisterConnection.TryCreate(context.Connection) is not { } connection)
        {
            return RealtimeRegisterOutcomes.Denied<RegistrarAvailability>();
        }

        if (RealtimeRegisterDomainName.TryParse(context.DomainName) is not { } domain)
        {
            return ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Refused(
                RegistrarRefusalReason.DomainUnavailable);
        }

        var reply = await _api.CheckAvailabilityAsync(connection, domain, ct);
        return reply.Failure is { } failure
            ? RealtimeRegisterOutcomes.Refused<RegistrarAvailability>(failure, RegistrarRefusalReason.Other)
            : ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Done(reply.Value);
    }

    /// <summary>Registers a domain, unless the account already holds it.</summary>
    /// <param name="context">The account, the name, the period, the options and the contacts.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The order, <c>AlreadyApplied</c> for a domain the account holds, or a refusal. Nothing is sent before every
    /// input
    /// is checked, and a registration whose answer was lost is found by the read of the next attempt.
    /// </returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RegisterAsync(
        RegistrarRegisterContext context,
        CancellationToken ct)
    {
        if (RealtimeRegisterConnection.TryCreate(context.Connection) is not { } connection)
        {
            return RealtimeRegisterOutcomes.Denied<RegistrarOrder>();
        }

        // The registry attributes of a top level domain are contact properties in this API, which the plugin does not
        // send yet; an order that needs them is refused instead of being sent without them.
        if (context.ExtendedAttributes.Count > 0)
        {
            return Refused(RegistrarRefusalReason.TldNotSupported);
        }

        if (RealtimeRegisterDomainName.TryParse(context.DomainName) is not { } domain)
        {
            return Refused(RegistrarRefusalReason.DomainUnavailable);
        }

        if (RealtimeRegisterPeriod.MonthsOf(context.Years) is not { } months)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        if (RealtimeRegisterRoleContacts.TryOf(context.Contact, context.RoleContacts) is not { } contacts)
        {
            return Refused(RegistrarRefusalReason.ContactInvalid);
        }

        if (RealtimeRegisterHostName.NormalizeServers(context.Nameservers) is not { } nameservers)
        {
            return Refused(RegistrarRefusalReason.NameserverInvalid);
        }

        if (await AnswerFromHeldAsync(connection, domain, ct) is { } held)
        {
            return held;
        }

        var handles = await _contacts.EnsureAsync(connection, contacts, ct);
        if (handles.Failure is { } contactFailure)
        {
            return RealtimeRegisterOutcomes.Refused<RegistrarOrder>(
                contactFailure,
                RegistrarRefusalReason.ContactInvalid);
        }

        var registration = new RealtimeRegisterRegistration(
            domain,
            months,
            context.WhoisPrivacy,
            context.AutoRenew,
            nameservers,
            handles.Value);
        var reply = await _api.RegisterAsync(connection, registration, ct);
        if (reply.Failure == RealtimeRegisterFailure.ObjectExists)
        {
            // The name exists at the registry. When it is this account's, an earlier attempt registered it.
            return await AnswerFromHeldAsync(connection, domain, ct)
                ?? Refused(RegistrarRefusalReason.DomainUnavailable);
        }

        return reply.Failure is { } failure
            ? RealtimeRegisterOutcomes.Refused<RegistrarOrder>(failure, RegistrarRefusalReason.Other)
            : Ordered(domain, reply.Value);
    }

    /// <summary>Starts an incoming transfer, unless one is under way or the account already holds the domain.</summary>
    /// <param name="context">The account, the name, the authorization code and the contacts.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, <c>AlreadyApplied</c> for a transfer under way or done, or a refusal.</returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> TransferAsync(
        RegistrarTransferContext context,
        CancellationToken ct)
    {
        if (RealtimeRegisterConnection.TryCreate(context.Connection) is not { } connection)
        {
            return RealtimeRegisterOutcomes.Denied<RegistrarOrder>();
        }

        if (context.ExtendedAttributes.Count > 0)
        {
            return Refused(RegistrarRefusalReason.TldNotSupported);
        }

        if (RealtimeRegisterDomainName.TryParse(context.DomainName) is not { } domain)
        {
            return Refused(RegistrarRefusalReason.DomainUnavailable);
        }

        if (RealtimeRegisterPeriod.MonthsOf(context.Years) is not { } months)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        var code = context.EppCode.Trim();
        if (code.Length is < RealtimeRegisterLimits.MinLength or > RealtimeRegisterLimits.MaxAuthCodeLength)
        {
            return Refused(RegistrarRefusalReason.EppCodeInvalid);
        }

        if (RealtimeRegisterRoleContacts.TryOf(context.Contact, context.RoleContacts) is not { } contacts)
        {
            return Refused(RegistrarRefusalReason.ContactInvalid);
        }

        if (await AnswerFromTransferAsync(connection, domain, ct) is { } started)
        {
            return started;
        }

        var handles = await _contacts.EnsureAsync(connection, contacts, ct);
        if (handles.Failure is { } contactFailure)
        {
            return RealtimeRegisterOutcomes.Refused<RegistrarOrder>(
                contactFailure,
                RegistrarRefusalReason.ContactInvalid);
        }

        var transfer = new RealtimeRegisterTransfer(domain, code, months, context.WhoisPrivacy, handles.Value);
        var reply = await _api.TransferAsync(connection, transfer, ct);
        return reply.Failure switch
        {
            null => Ordered(domain, reply.Value),
            RealtimeRegisterFailure.ObjectExists => await AnswerFromTransferAsync(connection, domain, ct)
                ?? Refused(RegistrarRefusalReason.TransferNotAllowed),
            RealtimeRegisterFailure.StateConflict => Refused(RegistrarRefusalReason.TransferNotAllowed),
            { } failure => RealtimeRegisterOutcomes.Refused<RegistrarOrder>(failure, RegistrarRefusalReason.Other),
        };
    }

    /// <summary>Renews a domain, unless its expiry already shows the renewal.</summary>
    /// <param name="context">The account, the domain, the years and the expiry the host holds.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The order with the new expiry, <c>AlreadyApplied</c> when the expiry is already there, <c>NotFound</c> or a
    /// refusal.
    /// </returns>
    /// <exception cref="RealtimeRegisterUnexpectedReplyException">
    /// The host holds an expiry but the domain details carry none, so whether the renewal was done is not known.
    /// </exception>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RenewAsync(
        RegistrarRenewContext context,
        CancellationToken ct)
    {
        if (RealtimeRegisterPeriod.MonthsOf(context.Years) is not { } months)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } loadFailure)
        {
            return RealtimeRegisterOutcomes.ValueFailure<RegistrarOrder>(loadFailure, RegistrarRefusalReason.Other);
        }

        if (context.CurrentExpiresAt is { } held)
        {
            var expires = loaded.Value.ExpiresAt
                ?? throw new RealtimeRegisterUnexpectedReplyException(
                    RealtimeRegisterOperations.GetDomain,
                    "the domain shows no expiry");
            if (expires >= held.AddYears(context.Years))
            {
                return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(
                    new RegistrarOrder(loaded.Name.Name, expires, false));
            }
        }

        var reply = await _api.RenewAsync(loaded.Connection, loaded.Name, months, loaded.Value.ExpiresAt, ct);
        return reply.Failure is { } failure
            ? RealtimeRegisterOutcomes.ValueFailure<RegistrarOrder>(failure, RegistrarRefusalReason.Other)
            : ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
                new RegistrarOrder(loaded.Name.Name, reply.Value.ExpiresAt, false));
    }

    /// <summary>Asks whether a registration or a transfer Realtime Register accepted is now active.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The order, still polling while the domain or its transfer is pending; a refusal for a transfer that ended
    /// without the domain moving; <c>NotFound</c> when neither the domain nor a transfer is there.
    /// </returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> CheckDomainActiveAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is null)
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(OrderOf(loaded.Value));
        }

        if (loaded.Failure != RealtimeRegisterFailure.NotFound)
        {
            return RealtimeRegisterOutcomes.Refused<RegistrarOrder>(loaded.Failure.Value, RegistrarRefusalReason.Other);
        }

        var transfer = await _loader.LoadTransferAsync(context.Connection, context.Domain, ct);
        if (transfer.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ValueFailure<RegistrarOrder>(failure, RegistrarRefusalReason.Other);
        }

        return transfer.Value switch
        {
            { Incoming: true, State: RealtimeRegisterTransferState.Pending } =>
                ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
                    new RegistrarOrder(transfer.Name.Name, null, true)),
            { Incoming: true, State: RealtimeRegisterTransferState.Ended } =>
                Refused(RegistrarRefusalReason.TransferNotAllowed),
            _ => ValueResult<RegistrarOrder, RegistrarRefusalReason>.NotFound(),
        };
    }

    /// <summary>Cancels an incoming transfer that has not completed.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> for a transfer that already ended, <c>NotFound</c> when there is no
    /// incoming transfer, or <c>TransferNotAllowed</c> for one that completed or that the API will not cancel.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> CancelTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var transfer = await _loader.LoadTransferAsync(context.Connection, context.Domain, ct);
        if (transfer.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ActionFailure(failure, RegistrarRefusalReason.TransferNotAllowed);
        }

        switch (transfer.Value)
        {
            case { Incoming: false }:
                return OperationResult<RegistrarRefusalReason>.NotFound();
            case { State: RealtimeRegisterTransferState.Ended }:
                return OperationResult<RegistrarRefusalReason>.AlreadyDone();
            case { State: RealtimeRegisterTransferState.Completed }:
                return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.TransferNotAllowed);
            default:
                var reply = await _api.CancelProcessAsync(transfer.Connection, transfer.Value.ProcessId, ct);
                return reply.Failure is { } cancelFailure
                    ? RealtimeRegisterOutcomes.ActionFailure(cancelFailure, RegistrarRefusalReason.TransferNotAllowed)
                    : OperationResult<RegistrarRefusalReason>.Done();
        }
    }

    /// <summary>Answers an order from what the account holds, when it holds the domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain about to be ordered.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>AlreadyApplied</c> with the order of a domain the account holds, a refusal when the read was refused, and
    /// null when the account holds nothing under the name and the order may go on.
    /// </returns>
    private async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>?> AnswerFromHeldAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        CancellationToken ct)
    {
        var held = await _api.GetDomainAsync(connection, domain, ct);
        if (held.Failure is { } failure)
        {
            return failure == RealtimeRegisterFailure.NotFound
                ? null
                : RealtimeRegisterOutcomes.Refused<RegistrarOrder>(failure, RegistrarRefusalReason.Other);
        }

        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(OrderOf(held.Value));
    }

    /// <summary>
    /// Answers a transfer from what the account holds: the domain itself, or an incoming transfer that is under way.
    /// </summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain about to be transferred in.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>AlreadyApplied</c> for a domain the account holds or a transfer that is still running, a refusal when a read
    /// was refused, and null when a new transfer may be ordered: no transfer, or only one that ended or went out.
    /// </returns>
    private async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>?> AnswerFromTransferAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName domain,
        CancellationToken ct)
    {
        if (await AnswerFromHeldAsync(connection, domain, ct) is { } held)
        {
            return held;
        }

        var transfer = await _api.GetTransferAsync(connection, domain, ct);
        if (transfer.Failure is { } failure)
        {
            return failure == RealtimeRegisterFailure.NotFound
                ? null
                : RealtimeRegisterOutcomes.Refused<RegistrarOrder>(failure, RegistrarRefusalReason.Other);
        }

        return transfer.Value is { Incoming: true, State: RealtimeRegisterTransferState.Pending }
            ? ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(
                new RegistrarOrder(domain.Name, null, true))
            : null;
    }

    /// <summary>Builds the order of a registration or a transfer the API accepted.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="result">What the API answered.</param>
    /// <returns>The order, with the domain name as the reference, polling until the API reports it done.</returns>
    private static ValueResult<RegistrarOrder, RegistrarRefusalReason> Ordered(
        RealtimeRegisterDomainName domain,
        RealtimeRegisterOrderResult result)
    {
        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
            new RegistrarOrder(domain.Name, result.ExpiresAt, !result.Completed));
    }

    /// <summary>Builds the order of a domain the account holds.</summary>
    /// <param name="info">What the account holds.</param>
    /// <returns>The order, polling while the domain is pending; the domain name is the reference.</returns>
    private static RegistrarOrder OrderOf(RealtimeRegisterDomainInfo info)
    {
        return new RegistrarOrder(info.Name.Name, info.ExpiresAt, info.IsPending);
    }

    /// <summary>Builds a refusal.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<RegistrarOrder, RegistrarRefusalReason> Refused(RegistrarRefusalReason reason)
    {
        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Refused(reason);
    }
}
