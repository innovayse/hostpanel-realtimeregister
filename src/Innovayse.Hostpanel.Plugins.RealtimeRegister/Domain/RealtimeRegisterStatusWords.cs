using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>
/// The status words of a domain and of a transfer that the plugin acts on, written once and matched by exact ordinal
/// comparison. A word not listed here is kept as it is and never acted on.
/// </summary>
internal static class RealtimeRegisterStatusWords
{
    /// <summary>
    /// The domain status that forbids a transfer, set and removed by the registrar. The API only lets the client
    /// statuses be added or removed, so this is the registrar lock.
    /// </summary>
    public const string ClientTransferProhibited = "CLIENT_TRANSFER_PROHIBITED";

    /// <summary>The domain status of a domain whose transfer in has not finished.</summary>
    public const string PendingTransfer = "PENDING_TRANSFER";

    /// <summary>The domain status of a domain that waits for the registry to validate it.</summary>
    public const string PendingValidation = "PENDING_VALIDATION";

    /// <summary>The transfer statuses of a transfer that stopped without the domain moving.</summary>
    private static readonly string[] TransferEnded = ["cancelled", "rejected", "failed"];

    /// <summary>The transfer status of a transfer that is done.</summary>
    private const string TransferCompleted = "completed";

    /// <summary>Tells whether a domain carries the registrar lock.</summary>
    /// <param name="statuses">The status words of the domain.</param>
    /// <returns>True when the transfer prohibition of the client is set.</returns>
    public static bool IsLocked(IReadOnlyList<string> statuses)
    {
        return statuses.Contains(ClientTransferProhibited, StringComparer.Ordinal);
    }

    /// <summary>Tells whether a domain is still waiting for a transfer or a validation to finish.</summary>
    /// <param name="statuses">The status words of the domain.</param>
    /// <returns>True while a transfer or a validation is pending.</returns>
    public static bool IsPending(IReadOnlyList<string> statuses)
    {
        return statuses.Any(status => status is PendingTransfer or PendingValidation);
    }

    /// <summary>
    /// Builds the status list that sets or removes the registrar lock. The API documents that only the client statuses
    /// may be added or removed and that the others must stay as they are, so the list keeps every other word unchanged.
    /// </summary>
    /// <param name="statuses">The status words of the domain now.</param>
    /// <param name="locked">The wanted state.</param>
    /// <returns>The list to send.</returns>
    public static IReadOnlyList<string> WithLock(IReadOnlyList<string> statuses, bool locked)
    {
        var others = statuses.Where(status => status != ClientTransferProhibited).ToList();
        if (locked)
        {
            others.Add(ClientTransferProhibited);
        }

        return others;
    }

    /// <summary>Reads the state of a transfer from its status word.</summary>
    /// <param name="status">The status word, possibly null.</param>
    /// <returns>
    /// The state. The documented words of a running transfer (<c>pendingwhois</c>, <c>pendingfoa</c>,
    /// <c>pendingvalidation</c>, <c>pending</c>, <c>approved</c>) are pending, and so is an unknown or missing word, so
    /// the plugin never orders a second transfer while it cannot
    /// tell whether the first is still running.
    /// </returns>
    public static RealtimeRegisterTransferState TransferStateOf(string? status)
    {
        if (status == TransferCompleted)
        {
            return RealtimeRegisterTransferState.Completed;
        }

        return TransferEnded.Contains(status, StringComparer.Ordinal)
            ? RealtimeRegisterTransferState.Ended
            : RealtimeRegisterTransferState.Pending;
    }
}
