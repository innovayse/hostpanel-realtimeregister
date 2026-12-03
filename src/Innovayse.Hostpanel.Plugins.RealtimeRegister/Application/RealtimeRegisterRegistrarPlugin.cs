using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;

/// <summary>
/// The Realtime Register domain registrar plugin: the entry point named in <c>plugin.json</c>. It implements the domain
/// operations of <see cref="IRegistrarOperationsPlugin"/> and hands each one to the class that owns it. It is the one
/// place that composes the Infrastructure client, since the host builds the plugin from its configuration and the
/// transport it passes in.
/// </summary>
/// <remarks>
/// <para>
/// One plugin serves one Realtime Register customer, which arrives in every call as a <see cref="RegistrarConnection"/>
/// (the customer handle as the account name and the API key); the plugin keeps no state between calls. A refusal, a
/// domain the account does not hold and an operation the API lacks are outcomes. The plugin throws only when it does
/// not know what happened. The key, the authorization code, the contacts and the API's own sentences never reach a
/// result, a log line or an exception message.
/// </para>
/// <para>
/// The API documents no WHOIS lookup, no e-mail forwarding service and no switch for DNS hosting, so
/// <see cref="IRegistrarWhoisPlugin"/>, <see cref="IRegistrarEmailForwardingPlugin"/> and
/// <see cref="IRegistrarDnsManagementPlugin"/> are not implemented and the manifest does not declare them. The price
/// list is not read either: see <see cref="GetTldPricingAsync"/>.
/// </para>
/// </remarks>
public sealed class RealtimeRegisterRegistrarPlugin : RegistrarProviderBase, IRegistrarOperationsPlugin, IPluginStatus
{
    /// <summary>The plugin id as declared in plugin.json.</summary>
    public const string PluginId = "realtimeregister";

    /// <summary>The operations that sell a domain.</summary>
    private readonly RealtimeRegisterOrderOperations _orders;

    /// <summary>The operations that change or read the settings of a domain.</summary>
    private readonly RealtimeRegisterSettingsOperations _settings;

    /// <summary>The DNS operations.</summary>
    private readonly RealtimeRegisterDnsOperations _dns;

    /// <summary>The operation about the account.</summary>
    private readonly RealtimeRegisterAccountOperations _account;

    /// <summary>Initializes the plugin; the host builds it from its configuration and its transport.</summary>
    /// <param name="configuration">Composed configuration carrying the plugin settings.</param>
    /// <param name="logger">Structured logger, also used by the API client.</param>
    /// <param name="transport">The host's transport, the only way the plugin reaches Realtime Register.</param>
    public RealtimeRegisterRegistrarPlugin(
        IConfiguration configuration,
        ILogger<RealtimeRegisterRegistrarPlugin> logger,
        IPanelTransport transport)
        : this(configuration, logger, transport, RealtimeRegisterLimits.ResponseDeadline, TimeProvider.System)
    {
    }

    /// <summary>Initializes the plugin with the deadline and the clock chosen by the caller.</summary>
    /// <param name="configuration">Composed configuration carrying the plugin settings.</param>
    /// <param name="logger">Structured logger, also used by the API client.</param>
    /// <param name="transport">The host's transport, the only way the plugin reaches Realtime Register.</param>
    /// <param name="deadline">The longest a whole call may take.</param>
    /// <param name="time">The clock that runs the deadline of a call.</param>
    internal RealtimeRegisterRegistrarPlugin(
        IConfiguration configuration,
        ILogger<RealtimeRegisterRegistrarPlugin> logger,
        IPanelTransport transport,
        TimeSpan deadline,
        TimeProvider time)
        : base(PluginId, configuration, logger)
    {
        var api = new RealtimeRegisterApiClient(new RealtimeRegisterHttp(transport, deadline, time), logger);
        var loader = new RealtimeRegisterDomainLoader(api);
        var contacts = new RealtimeRegisterContactProvisioner(api);
        _orders = new RealtimeRegisterOrderOperations(api, loader, contacts);
        _settings = new RealtimeRegisterSettingsOperations(api, loader, contacts);
        _dns = new RealtimeRegisterDnsOperations(api, loader);
        _account = new RealtimeRegisterAccountOperations(api, logger);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarAvailability, RegistrarRefusalReason>> CheckAvailabilityAsync(
        RegistrarAvailabilityContext context,
        CancellationToken ct)
    {
        return _orders.CheckAvailabilityAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RegisterAsync(
        RegistrarRegisterContext context,
        CancellationToken ct)
    {
        return _orders.RegisterAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> TransferAsync(
        RegistrarTransferContext context,
        CancellationToken ct)
    {
        return _orders.TransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RenewAsync(
        RegistrarRenewContext context,
        CancellationToken ct)
    {
        return _orders.RenewAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> CheckDomainActiveAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _orders.CheckDomainActiveAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> CancelTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _orders.CancelTransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> InitiateOutgoingTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _settings.InitiateOutgoingTransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarEppCode, RegistrarRefusalReason>> GetEppCodeAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _settings.GetEppCodeAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetNameserversAsync(
        RegistrarNameserversContext context,
        CancellationToken ct)
    {
        return _settings.SetNameserversAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetAutoRenewAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _settings.SetAutoRenewAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetWhoisPrivacyAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _settings.SetWhoisPrivacyAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetRegistrarLockAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _settings.SetRegistrarLockAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarContact, RegistrarRefusalReason>> GetContactAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _settings.GetContactAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetContactAsync(
        RegistrarContactContext context,
        CancellationToken ct)
    {
        return _settings.SetContactAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>> GetDnsRecordsAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _dns.GetDnsRecordsAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> AddDnsRecordAsync(
        RegistrarDnsRecordContext context,
        CancellationToken ct)
    {
        return _dns.AddDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> UpdateDnsRecordAsync(
        RegistrarDnsRecordUpdateContext context,
        CancellationToken ct)
    {
        return _dns.UpdateDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> DeleteDnsRecordAsync(
        RegistrarDnsRecordRemovalContext context,
        CancellationToken ct)
    {
        return _dns.DeleteDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Not supported. The API has a price list (<c>GET /v2/customers/{customer}/pricelist</c>), but its documentation
    /// defines neither the format of the <c>product</c> that would name a top level domain nor the values of
    /// <c>action</c>, and does not say whether a price is for one year or for the minimum period of the registry.
    /// Turning those rows into prices per top level domain and per year would be a guess, and a wrong price is sold to
    /// customers, so the plugin answers that it does not read prices.
    /// </remarks>
    public Task<ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>> GetTldPricingAsync(
        RegistrarPricingContext context,
        CancellationToken ct)
    {
        return Task.FromResult(ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>.NotSupported());
    }

    /// <inheritdoc/>
    public Task<PanelConnectionTestResult> TestConnectionAsync(
        RegistrarTestConnectionContext context,
        CancellationToken ct)
    {
        return _account.TestConnectionAsync(context, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Reads the saved settings (the status check has no connection to take them from) and runs the connection test,
    /// the read of the customer's credit, with them. The detail never carries the key or a word the API wrote.
    /// </remarks>
    public async Task<PluginStatusReport> GetStatusAsync(CancellationToken ct)
    {
        var testMode = bool.TryParse(GetConfig(RealtimeRegisterConfigKeys.TestMode), out var saved)
            ? saved
            : RealtimeRegisterConfigKeys.TestModeDefault;
        var connection = new RegistrarConnection(
            GetConfig(RealtimeRegisterConfigKeys.CustomerHandle),
            GetConfig(RealtimeRegisterConfigKeys.ApiKey),
            null,
            null,
            testMode);
        var test = await TestConnectionAsync(new RegistrarTestConnectionContext(connection), ct);
        return RealtimeRegisterStatusReports.From(test, connection);
    }
}
