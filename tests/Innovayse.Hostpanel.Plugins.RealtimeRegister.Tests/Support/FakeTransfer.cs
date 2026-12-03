namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

/// <summary>The most recent transfer of a domain the fake knows.</summary>
internal sealed class FakeTransfer
{
    /// <summary>Gets or sets the status word, one of the documented ones.</summary>
    public string Status { get; set; } = "pending";

    /// <summary>Gets or sets the direction: <c>IN</c> or <c>OUT</c>.</summary>
    public string Type { get; set; } = "IN";

    /// <summary>Gets or sets the id of the process.</summary>
    public long ProcessId { get; set; }
}
