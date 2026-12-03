using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;

/// <summary>
/// Reads the state Realtime Register holds before an operation changes it. Every change starts here, so a repeat finds
/// the work already done and is answered as such, and a domain the account does not hold is told apart from a refusal.
/// </summary>
internal sealed class RealtimeRegisterDomainLoader
{
    /// <summary>The calls to Realtime Register.</summary>
    private readonly IRealtimeRegisterApi _api;

    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterDomainLoader"/> class.</summary>
    /// <param name="api">The calls to Realtime Register.</param>
    public RealtimeRegisterDomainLoader(IRealtimeRegisterApi api)
    {
        _api = api;
    }

    /// <summary>Reads what the account holds for a domain.</summary>
    /// <param name="raw">The account as the host hands it over.</param>
    /// <param name="domain">The domain the host names.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The domain, or the failure: access denied for an account that is not configured, not found for a name that
    /// cannot be a domain or a domain the account does not hold, or the refusal of Realtime Register.
    /// </returns>
    public Task<RealtimeRegisterLoaded<RealtimeRegisterDomainInfo>> LoadDomainAsync(
        RegistrarConnection raw,
        RegistrarDomain domain,
        CancellationToken ct)
    {
        return LoadAsync(raw, domain.Name, (connection, name) => _api.GetDomainAsync(connection, name, ct));
    }

    /// <summary>Reads every record of the zone of a domain.</summary>
    /// <param name="raw">The account as the host hands it over.</param>
    /// <param name="domain">The domain the host names.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The records, or the failure, as for <see cref="LoadDomainAsync"/>.</returns>
    public Task<RealtimeRegisterLoaded<IReadOnlyList<RealtimeRegisterZoneRecord>>> LoadZoneAsync(
        RegistrarConnection raw,
        RegistrarDomain domain,
        CancellationToken ct)
    {
        return LoadAsync(raw, domain.Name, (connection, name) => _api.GetZoneRecordsAsync(connection, name, ct));
    }

    /// <summary>Reads the most recent transfer of a domain.</summary>
    /// <param name="raw">The account as the host hands it over.</param>
    /// <param name="domain">The domain the host names.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The transfer, or the failure, as for <see cref="LoadDomainAsync"/>; not found when there is none.
    /// </returns>
    public Task<RealtimeRegisterLoaded<RealtimeRegisterTransferInfo>> LoadTransferAsync(
        RegistrarConnection raw,
        RegistrarDomain domain,
        CancellationToken ct)
    {
        return LoadAsync(raw, domain.Name, (connection, name) => _api.GetTransferAsync(connection, name, ct));
    }

    /// <summary>Checks the account and the name, and then reads what the account holds with the given call.</summary>
    /// <typeparam name="T">What the call reads.</typeparam>
    /// <param name="raw">The account as the host hands it over.</param>
    /// <param name="domain">The domain name the host names.</param>
    /// <param name="read">Reads from Realtime Register with the checked account and the checked name.</param>
    /// <returns>What was read, or the failure.</returns>
    private static async Task<RealtimeRegisterLoaded<T>> LoadAsync<T>(
        RegistrarConnection raw,
        string domain,
        Func<RealtimeRegisterConnection, RealtimeRegisterDomainName, Task<RealtimeRegisterReply<T>>> read)
        where T : class
    {
        if (RealtimeRegisterConnection.TryCreate(raw) is not { } connection)
        {
            return RealtimeRegisterLoaded<T>.Failed(RealtimeRegisterFailure.AccessDenied);
        }

        if (RealtimeRegisterDomainName.TryParse(domain) is not { } name)
        {
            return RealtimeRegisterLoaded<T>.Failed(RealtimeRegisterFailure.NotFound);
        }

        var reply = await read(connection, name);
        return reply.Failure is { } failure
            ? RealtimeRegisterLoaded<T>.Failed(failure)
            : RealtimeRegisterLoaded<T>.Found(connection, name, reply.Value);
    }
}
