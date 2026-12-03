using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;

/// <summary>
/// The operations that change or read the settings of a domain the account holds: nameservers, the switches, the
/// authorization code and the contacts. Each one reads the domain first, so a state that is already as wanted is
/// answered as already applied and nothing is sent. Every change is one domain update.
/// </summary>
internal sealed class RealtimeRegisterSettingsOperations
{
    /// <summary>The calls to Realtime Register.</summary>
    private readonly IRealtimeRegisterApi _api;

    /// <summary>Reads what the account holds before an operation changes it.</summary>
    private readonly RealtimeRegisterDomainLoader _loader;

    /// <summary>Creates the contacts a contact change points at.</summary>
    private readonly RealtimeRegisterContactProvisioner _contacts;

    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterSettingsOperations"/> class.</summary>
    /// <param name="api">The calls to Realtime Register.</param>
    /// <param name="loader">Reads what the account holds before an operation changes it.</param>
    /// <param name="contacts">Creates the contacts a contact change points at.</param>
    public RealtimeRegisterSettingsOperations(
        IRealtimeRegisterApi api,
        RealtimeRegisterDomainLoader loader,
        RealtimeRegisterContactProvisioner contacts)
    {
        _api = api;
        _loader = loader;
        _contacts = contacts;
    }

    /// <summary>
    /// Prepares a domain to leave: removes the registrar lock. The authorization code is part of the domain details and
    /// is then read separately.
    /// </summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> for a domain that is not locked, <c>NotFound</c> or a refusal.
    /// </returns>
    public Task<OperationResult<RegistrarRefusalReason>> InitiateOutgoingTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return SetLockAsync(context.Connection, context.Domain, false, ct);
    }

    /// <summary>Reads the authorization code of a domain.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The code, <c>NotFound</c>, or a refusal when the details carry no code for the domain.</returns>
    public async Task<ValueResult<RegistrarEppCode, RegistrarRefusalReason>> GetEppCodeAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ValueFailure<RegistrarEppCode>(failure, RegistrarRefusalReason.Other);
        }

        return loaded.Value.AuthCode is { Length: > 0 } code
            ? ValueResult<RegistrarEppCode, RegistrarRefusalReason>.Done(new RegistrarEppCode(code))
            : ValueResult<RegistrarEppCode, RegistrarRefusalReason>.Refused(RegistrarRefusalReason.TransferNotAllowed);
    }

    /// <summary>Replaces the nameservers of a domain.</summary>
    /// <param name="context">The account, the domain and the complete list.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c> for the same servers, <c>NotFound</c> or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetNameserversAsync(
        RegistrarNameserversContext context,
        CancellationToken ct)
    {
        if (RealtimeRegisterHostName.NormalizeServers(context.Nameservers) is not { Count: > 0 } wanted)
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.NameserverInvalid);
        }

        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ActionFailure(failure, RegistrarRefusalReason.NameserverInvalid);
        }

        if (RealtimeRegisterHostName.SameServers(loaded.Value.Nameservers, wanted))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        return await ChangeAsync(
            loaded,
            new RealtimeRegisterDomainChange(Nameservers: wanted),
            RegistrarRefusalReason.NameserverInvalid,
            ct);
    }

    /// <summary>Switches the automatic renewal of a domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> for a domain already in the state, <c>NotFound</c> or a refusal.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetAutoRenewAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        if (loaded.Value.AutoRenew == context.Enabled)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        return await ChangeAsync(
            loaded,
            new RealtimeRegisterDomainChange(AutoRenew: context.Enabled),
            RegistrarRefusalReason.Other,
            ct);
    }

    /// <summary>Switches the privacy protection of a domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> for a domain already in the state, <c>NotFound</c> or a refusal.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetWhoisPrivacyAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        if (loaded.Value.Privacy == context.Enabled)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        return await ChangeAsync(
            loaded,
            new RealtimeRegisterDomainChange(Privacy: context.Enabled),
            RegistrarRefusalReason.Other,
            ct);
    }

    /// <summary>Switches the registrar lock of a domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> for a domain already in the state, <c>NotFound</c> or a refusal.
    /// </returns>
    public Task<OperationResult<RegistrarRefusalReason>> SetRegistrarLockAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return SetLockAsync(context.Connection, context.Domain, context.Enabled, ct);
    }

    /// <summary>Reads the registrant contact of a domain.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The contact, <c>NotFound</c> when there is no domain or no registrant contact, or a refusal.</returns>
    public async Task<ValueResult<RegistrarContact, RegistrarRefusalReason>> GetContactAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ValueFailure<RegistrarContact>(failure, RegistrarRefusalReason.Other);
        }

        if (loaded.Value.Registrant is not { } handle || !RealtimeRegisterConnection.IsHandle(handle))
        {
            return ValueResult<RegistrarContact, RegistrarRefusalReason>.NotFound();
        }

        var contact = await _api.GetContactAsync(loaded.Connection, handle, ct);
        return contact.Failure is { } contactFailure
            ? RealtimeRegisterOutcomes.ValueFailure<RegistrarContact>(contactFailure, RegistrarRefusalReason.Other)
            : ValueResult<RegistrarContact, RegistrarRefusalReason>.Done(contact.Value.ToRegistrar());
    }

    /// <summary>Points a domain at new contacts: the registrant and the contacts of the other roles.</summary>
    /// <param name="context">The account, the domain, the registrant and the contacts of the other roles.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> when the domain already points at these contacts, <c>NotFound</c> or a
    /// refusal; <c>TldNotSupported</c> when the host sent registry attributes the plugin cannot send.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetContactAsync(
        RegistrarContactContext context,
        CancellationToken ct)
    {
        if (context.ExtendedAttributes.Count > 0)
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.TldNotSupported);
        }

        if (RealtimeRegisterRoleContacts.TryOf(context.Contact, context.RoleContacts) is not { } contacts)
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.ContactInvalid);
        }

        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ActionFailure(failure, RegistrarRefusalReason.ContactInvalid);
        }

        if (contacts.Handles().AreHeldBy(loaded.Value))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var handles = await _contacts.EnsureAsync(loaded.Connection, contacts, ct);
        if (handles.Failure is { } contactFailure)
        {
            return RealtimeRegisterOutcomes.ActionFailure(contactFailure, RegistrarRefusalReason.ContactInvalid);
        }

        return await ChangeAsync(
            loaded,
            new RealtimeRegisterDomainChange(Handles: handles.Value),
            RegistrarRefusalReason.ContactInvalid,
            ct);
    }

    /// <summary>Sets or removes the registrar lock, keeping every other status word as it is.</summary>
    /// <param name="raw">The account as the host hands it over.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="locked">The wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    private async Task<OperationResult<RegistrarRefusalReason>> SetLockAsync(
        RegistrarConnection raw,
        RegistrarDomain domain,
        bool locked,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(raw, domain, ct);
        if (loaded.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        if (loaded.Value.Locked == locked)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var statuses = RealtimeRegisterStatusWords.WithLock(loaded.Value.Statuses, locked);
        return await ChangeAsync(
            loaded,
            new RealtimeRegisterDomainChange(Statuses: statuses),
            RegistrarRefusalReason.Other,
            ct);
    }

    /// <summary>Sends a domain update and answers it.</summary>
    /// <param name="loaded">The domain as it was read.</param>
    /// <param name="change">The change.</param>
    /// <param name="whenInvalid">What a rejected request means for the operation.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> or the refusal.</returns>
    private async Task<OperationResult<RegistrarRefusalReason>> ChangeAsync(
        RealtimeRegisterLoaded<RealtimeRegisterDomainInfo> loaded,
        RealtimeRegisterDomainChange change,
        RegistrarRefusalReason whenInvalid,
        CancellationToken ct)
    {
        var reply = await _api.UpdateDomainAsync(loaded.Connection, loaded.Name, change, ct);
        return reply.Failure is { } failure
            ? RealtimeRegisterOutcomes.ActionFailure(failure, whenInvalid)
            : OperationResult<RegistrarRefusalReason>.Done();
    }
}
