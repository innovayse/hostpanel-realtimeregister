namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

/// <summary>Where an incoming transfer stands, read from the status word of the transfer information.</summary>
internal enum RealtimeRegisterTransferState
{
    /// <summary>
    /// The transfer is still under way (<c>pendingwhois</c>, <c>pendingfoa</c>, <c>pendingvalidation</c>,
    /// <c>pending</c> or <c>approved</c>), or the word is not one the plugin knows, so a new order must not be placed.
    /// </summary>
    Pending = 1,

    /// <summary>The transfer is done (<c>completed</c>).</summary>
    Completed = 2,

    /// <summary>
    /// The transfer stopped without the domain moving (<c>cancelled</c>, <c>rejected</c> or <c>failed</c>).
    /// </summary>
    Ended = 3,
}
