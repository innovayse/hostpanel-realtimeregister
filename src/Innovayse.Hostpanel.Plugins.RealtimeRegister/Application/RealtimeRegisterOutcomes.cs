using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;

/// <summary>
/// The one place a failure of Realtime Register becomes an outcome of the SDK, so every operation answers the same way.
/// </summary>
internal static class RealtimeRegisterOutcomes
{
    /// <summary>Gets the SDK's refusal reason for a failure.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a rejected request means for the operation that sent it.</param>
    /// <returns>
    /// The reason. A missing object is answered before this is asked, so it maps to the generic reason only as a last
    /// resort. A state that does not allow the operation and a charge that needs an acknowledgment have no reason of
    /// their own in the contract, so they are the generic reason; an operation that knows better maps them itself.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="failure"/> is not a defined value.</exception>
    public static RegistrarRefusalReason ReasonOf(RealtimeRegisterFailure failure, RegistrarRefusalReason whenInvalid)
    {
        return failure switch
        {
            RealtimeRegisterFailure.ObjectExists => RegistrarRefusalReason.DomainUnavailable,
            RealtimeRegisterFailure.InsufficientFunds => RegistrarRefusalReason.InsufficientFunds,
            RealtimeRegisterFailure.AccessDenied => RegistrarRefusalReason.AccessDenied,
            RealtimeRegisterFailure.InvalidRequest => whenInvalid,
            RealtimeRegisterFailure.ContactInvalid => RegistrarRefusalReason.ContactInvalid,
            RealtimeRegisterFailure.TldNotSupported => RegistrarRefusalReason.TldNotSupported,
            RealtimeRegisterFailure.AuthCodeInvalid => RegistrarRefusalReason.EppCodeInvalid,
            RealtimeRegisterFailure.StateConflict => RegistrarRefusalReason.Other,
            RealtimeRegisterFailure.BillableAcknowledgmentNeeded => RegistrarRefusalReason.Other,
            RealtimeRegisterFailure.NotFound => RegistrarRefusalReason.Other,
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "Not a Realtime Register failure."),
        };
    }

    /// <summary>Answers a value operation that must never answer not found with a refusal.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a rejected request means for the operation.</param>
    /// <returns>A refusal.</returns>
    public static ValueResult<T, RegistrarRefusalReason> Refused<T>(
        RealtimeRegisterFailure failure,
        RegistrarRefusalReason whenInvalid)
        where T : class
    {
        return ValueResult<T, RegistrarRefusalReason>.Refused(ReasonOf(failure, whenInvalid));
    }

    /// <summary>Answers a value operation with what Realtime Register refused.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a rejected request means for the operation.</param>
    /// <returns>Not found for something the account does not hold, otherwise a refusal.</returns>
    public static ValueResult<T, RegistrarRefusalReason> ValueFailure<T>(
        RealtimeRegisterFailure failure,
        RegistrarRefusalReason whenInvalid)
        where T : class
    {
        return failure == RealtimeRegisterFailure.NotFound
            ? ValueResult<T, RegistrarRefusalReason>.NotFound()
            : Refused<T>(failure, whenInvalid);
    }

    /// <summary>Answers a change with what Realtime Register refused.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a rejected request means for the operation.</param>
    /// <returns>Not found for something the account does not hold, otherwise a refusal.</returns>
    public static OperationResult<RegistrarRefusalReason> ActionFailure(
        RealtimeRegisterFailure failure,
        RegistrarRefusalReason whenInvalid)
    {
        return failure == RealtimeRegisterFailure.NotFound
            ? OperationResult<RegistrarRefusalReason>.NotFound()
            : OperationResult<RegistrarRefusalReason>.Refused(ReasonOf(failure, whenInvalid));
    }

    /// <summary>Answers a value operation of an account that is not configured.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <returns>A refusal for access.</returns>
    public static ValueResult<T, RegistrarRefusalReason> Denied<T>()
        where T : class
    {
        return ValueResult<T, RegistrarRefusalReason>.Refused(RegistrarRefusalReason.AccessDenied);
    }
}
