using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>The answer to a call that changes something and answers nothing else.</summary>
internal sealed class RealtimeRegisterReply
{
    /// <summary>The reply of a change Realtime Register accepted.</summary>
    public static readonly RealtimeRegisterReply Accepted = new(null);

    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterReply"/> class.</summary>
    /// <param name="failure">Why Realtime Register refused, or null when it accepted.</param>
    private RealtimeRegisterReply(RealtimeRegisterFailure? failure)
    {
        Failure = failure;
    }

    /// <summary>Gets why Realtime Register refused, or null when it accepted.</summary>
    public RealtimeRegisterFailure? Failure { get; }

    /// <summary>Builds the reply of a change Realtime Register refused.</summary>
    /// <param name="failure">Why it refused.</param>
    /// <returns>The reply.</returns>
    public static RealtimeRegisterReply Refused(RealtimeRegisterFailure failure)
    {
        return new RealtimeRegisterReply(failure);
    }
}
