using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;

/// <summary>The answer to a call that reads something.</summary>
/// <typeparam name="T">What the call reads.</typeparam>
internal sealed class RealtimeRegisterReply<T>
    where T : class
{
    /// <summary>What the call read, or null when Realtime Register refused.</summary>
    private readonly T? _value;

    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterReply{T}"/> class.</summary>
    /// <param name="value">What the call read, or null when it was refused.</param>
    /// <param name="failure">Why Realtime Register refused, or null when it answered.</param>
    private RealtimeRegisterReply(T? value, RealtimeRegisterFailure? failure)
    {
        _value = value;
        Failure = failure;
    }

    /// <summary>Gets why Realtime Register refused, or null when it answered.</summary>
    public RealtimeRegisterFailure? Failure { get; }

    /// <summary>Gets what the call read. Ask only after <see cref="Failure"/> turned out to be null.</summary>
    /// <exception cref="InvalidOperationException">The call was refused, so it read nothing.</exception>
    public T Value => _value ?? throw new InvalidOperationException("A refused call read nothing.");

    /// <summary>Builds the reply of a call Realtime Register answered.</summary>
    /// <param name="value">What it read.</param>
    /// <returns>The reply.</returns>
    public static RealtimeRegisterReply<T> Answered(T value)
    {
        return new RealtimeRegisterReply<T>(value, null);
    }

    /// <summary>Builds the reply of a call Realtime Register refused.</summary>
    /// <param name="failure">Why it refused.</param>
    /// <returns>The reply.</returns>
    public static RealtimeRegisterReply<T> Refused(RealtimeRegisterFailure failure)
    {
        return new RealtimeRegisterReply<T>(null, failure);
    }
}
