using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Domain;

/// <summary>
/// The status words: the lock, the pending domain and the state of a transfer, matched by exact name.
/// </summary>
public sealed class RealtimeRegisterStatusWordsTests
{
    /// <summary>The lock is set and removed without touching any other word.</summary>
    [Fact]
    public void WithLock_SetAndRemoved_KeepsTheOtherWords()
    {
        var unlocked = RealtimeRegisterStatusWords.WithLock(["OK", "CLIENT_TRANSFER_PROHIBITED", "SERVER_HOLD"], false);
        var locked = RealtimeRegisterStatusWords.WithLock(["OK"], true);

        Assert.Equal(new[] { "OK", "SERVER_HOLD" }, unlocked);
        Assert.Equal(new[] { "OK", "CLIENT_TRANSFER_PROHIBITED" }, locked);
        Assert.True(RealtimeRegisterStatusWords.IsLocked(locked));
        Assert.False(RealtimeRegisterStatusWords.IsLocked(["client_transfer_prohibited"]));
    }

    /// <summary>
    /// The documented transfer words map to their state; anything else is pending, so nothing is ordered twice.
    /// </summary>
    /// <param name="status">The word.</param>
    /// <param name="expected">The state.</param>
    [Theory]
    [InlineData("pendingwhois", nameof(RealtimeRegisterTransferState.Pending))]
    [InlineData("pendingfoa", nameof(RealtimeRegisterTransferState.Pending))]
    [InlineData("pendingvalidation", nameof(RealtimeRegisterTransferState.Pending))]
    [InlineData("pending", nameof(RealtimeRegisterTransferState.Pending))]
    [InlineData("approved", nameof(RealtimeRegisterTransferState.Pending))]
    [InlineData("completed", nameof(RealtimeRegisterTransferState.Completed))]
    [InlineData("cancelled", nameof(RealtimeRegisterTransferState.Ended))]
    [InlineData("rejected", nameof(RealtimeRegisterTransferState.Ended))]
    [InlineData("failed", nameof(RealtimeRegisterTransferState.Ended))]
    [InlineData("Completed", nameof(RealtimeRegisterTransferState.Pending))]
    [InlineData(null, nameof(RealtimeRegisterTransferState.Pending))]
    public void TransferStateOf_Words_MapByExactName(string? status, string expected)
    {
        Assert.Equal(expected, RealtimeRegisterStatusWords.TransferStateOf(status).ToString());
    }
}
