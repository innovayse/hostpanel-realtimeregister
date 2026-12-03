using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;

/// <summary>
/// The DNS operations of a domain whose zone Realtime Register hosts. The API updates a zone by its whole record list
/// and gives no id to a single record, so each change reads the zone, finds the record by type, name and value, and
/// writes the list that results; a repeat finds the work done. Records the host cannot represent are written back as
/// they were read.
/// </summary>
internal sealed class RealtimeRegisterDnsOperations
{
    /// <summary>The calls to Realtime Register.</summary>
    private readonly IRealtimeRegisterApi _api;

    /// <summary>Reads what the account holds before an operation changes it.</summary>
    private readonly RealtimeRegisterDomainLoader _loader;

    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterDnsOperations"/> class.</summary>
    /// <param name="api">The calls to Realtime Register.</param>
    /// <param name="loader">Reads what the account holds before an operation changes it.</param>
    public RealtimeRegisterDnsOperations(IRealtimeRegisterApi api, RealtimeRegisterDomainLoader loader)
    {
        _api = api;
        _loader = loader;
    }

    /// <summary>Reads the records of the zone that the host can represent.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The records, <c>NotFound</c> for a domain without a zone here, or a refusal.</returns>
    public async Task<ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>> GetDnsRecordsAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var zone = await _loader.LoadZoneAsync(context.Connection, context.Domain, ct);
        return zone.Failure is { } failure
            ? RealtimeRegisterOutcomes.ValueFailure<IReadOnlyList<RegistrarDnsRecord>>(
                failure,
                RegistrarRefusalReason.Other)
            : ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>.Done(
                RealtimeRegisterDnsRecords.Visible(zone.Value, zone.Name));
    }

    /// <summary>Adds a record, unless the zone already holds it.</summary>
    /// <param name="context">The account, the domain and the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> AddDnsRecordAsync(
        RegistrarDnsRecordContext context,
        CancellationToken ct)
    {
        if (!RealtimeRegisterDnsRecords.IsAcceptable(context.Record))
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.DnsRecordInvalid);
        }

        var zone = await _loader.LoadZoneAsync(context.Connection, context.Domain, ct);
        if (zone.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ActionFailure(failure, RegistrarRefusalReason.DnsRecordInvalid);
        }

        if (RealtimeRegisterDnsRecords.Holds(zone.Value, zone.Name, context.Record))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        return await WriteAsync(zone, RealtimeRegisterDnsRecords.Added(zone.Value, zone.Name, context.Record), ct);
    }

    /// <summary>Changes a record, unless the zone already shows the change.</summary>
    /// <param name="context">The account, the domain, the record as it is now and the content it should have.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> UpdateDnsRecordAsync(
        RegistrarDnsRecordUpdateContext context,
        CancellationToken ct)
    {
        if (!RealtimeRegisterDnsRecords.CanBeFound(context.Current)
            || !RealtimeRegisterDnsRecords.IsAcceptable(context.Updated))
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.DnsRecordInvalid);
        }

        var zone = await _loader.LoadZoneAsync(context.Connection, context.Domain, ct);
        if (zone.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ActionFailure(failure, RegistrarRefusalReason.DnsRecordInvalid);
        }

        var visible = RealtimeRegisterDnsRecords.Visible(zone.Value, zone.Name);
        var held = visible.FirstOrDefault(record => RealtimeRegisterDnsRecords.Same(record, context.Current));
        if (held is null)
        {
            // The record is gone. When the updated content is there, an earlier attempt did the work.
            return RealtimeRegisterDnsRecords.HoldsContent(zone.Value, zone.Name, context.Updated)
                ? OperationResult<RegistrarRefusalReason>.AlreadyDone()
                : OperationResult<RegistrarRefusalReason>.NotFound();
        }

        if (RealtimeRegisterDnsRecords.Satisfies(held, context.Updated))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var records = RealtimeRegisterDnsRecords.Replaced(zone.Value, zone.Name, context.Current, context.Updated);
        return await WriteAsync(zone, records, ct);
    }

    /// <summary>Removes a record, unless it is already gone.</summary>
    /// <param name="context">The account, the domain and the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> for a record that is gone, <c>NotFound</c> or a refusal.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> DeleteDnsRecordAsync(
        RegistrarDnsRecordRemovalContext context,
        CancellationToken ct)
    {
        if (!RealtimeRegisterDnsRecords.CanBeFound(context.Record))
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.DnsRecordInvalid);
        }

        var zone = await _loader.LoadZoneAsync(context.Connection, context.Domain, ct);
        if (zone.Failure is { } failure)
        {
            return RealtimeRegisterOutcomes.ActionFailure(failure, RegistrarRefusalReason.DnsRecordInvalid);
        }

        if (!RealtimeRegisterDnsRecords.Holds(zone.Value, zone.Name, context.Record))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        return await WriteAsync(zone, RealtimeRegisterDnsRecords.Without(zone.Value, zone.Name, context.Record), ct);
    }

    /// <summary>Writes the record list of a zone and answers the change.</summary>
    /// <param name="zone">The zone as it was read.</param>
    /// <param name="records">The complete record list the zone should have.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> or the refusal.</returns>
    private async Task<OperationResult<RegistrarRefusalReason>> WriteAsync(
        RealtimeRegisterLoaded<IReadOnlyList<RealtimeRegisterZoneRecord>> zone,
        IReadOnlyList<RealtimeRegisterZoneRecord> records,
        CancellationToken ct)
    {
        var reply = await _api.UpdateZoneRecordsAsync(zone.Connection, zone.Name, records, ct);
        return reply.Failure is { } failure
            ? RealtimeRegisterOutcomes.ActionFailure(failure, RegistrarRefusalReason.DnsRecordInvalid)
            : OperationResult<RegistrarRefusalReason>.Done();
    }
}
