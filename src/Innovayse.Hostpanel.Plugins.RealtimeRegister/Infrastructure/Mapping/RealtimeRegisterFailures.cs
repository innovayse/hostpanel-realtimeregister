using System.Net;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Mapping;

/// <summary>
/// The one place that turns a refused call into a <see cref="RealtimeRegisterFailure"/>. It reads the HTTP status and
/// the error type only, never a message, and it compares the type with an exact ordinal match against the names the
/// error page of the API lists. The error page documents every listed type of a refusal as a 400, besides 401, 403 and,
/// since API 2.18, 404 for an object in the address that does not exist; 429 and 5xx never get here.
/// </summary>
internal static class RealtimeRegisterFailures
{
    /// <summary>A referenced object does not exist.</summary>
    public const string ObjectDoesNotExist = "ObjectDoesNotExist";

    /// <summary>An object with the same name already exists.</summary>
    public const string ObjectExists = "ObjectExists";

    /// <summary>The account has too little credit.</summary>
    public const string InsufficientCredit = "InsufficientCreditException";

    /// <summary>The account has no active contract for the product.</summary>
    public const string NoContract = "NoContractException";

    /// <summary>The top level domain is not supported.</summary>
    public const string UnsupportedTld = "UnsupportedTld";

    /// <summary>The authorization code is invalid.</summary>
    public const string AuthCodeInvalid = "AuthCodeInvalidError";

    /// <summary>The status of the object does not allow the operation.</summary>
    public const string ObjectStatusProhibitsOperation = "ObjectStatusProhibitsOperation";

    /// <summary>A provider's constraints do not allow the contact update.</summary>
    public const string ContactUpdateValidation = "ContactUpdateValidationError";

    /// <summary>The operation costs extra and must be acknowledged with billables.</summary>
    public const string BillableAcknowledgmentNeeded = "BillableAcknowledgmentNeededException";

    /// <summary>Decides why Realtime Register refused a call.</summary>
    /// <param name="error">The parts of the answer the plugin may act on.</param>
    /// <param name="absenceIsKnown">
    /// Whether a missing object means that the account does not hold what the call reads; true only for the reads.
    /// </param>
    /// <returns>
    /// The failure, or null when the answer is not one the plugin can act on: a status the API does not document for a
    /// refusal (a redirect, a 409), or a 404 of a call that changes something.
    /// </returns>
    public static RealtimeRegisterFailure? Classify(RealtimeRegisterError error, bool absenceIsKnown)
    {
        switch (error.Status)
        {
            case HttpStatusCode.Unauthorized:
            case HttpStatusCode.Forbidden:
                return RealtimeRegisterFailure.AccessDenied;
            case HttpStatusCode.NotFound:
                return absenceIsKnown ? RealtimeRegisterFailure.NotFound : null;
            case HttpStatusCode.BadRequest:
                return ClassifyBadRequest(error.Type, absenceIsKnown);
            default:
                return null;
        }
    }

    /// <summary>Decides why the API refused a request with a 400.</summary>
    /// <param name="type">The error type, or null.</param>
    /// <param name="absenceIsKnown">
    /// Whether a missing object means that the account does not hold what the call reads.
    /// </param>
    /// <returns>
    /// The failure. Every documented 400 is a refusal: nothing was done. A type the plugin has no closer meaning for,
    /// or none at all, is an invalid request.
    /// </returns>
    private static RealtimeRegisterFailure ClassifyBadRequest(string? type, bool absenceIsKnown)
    {
        return type switch
        {
            ObjectDoesNotExist when absenceIsKnown => RealtimeRegisterFailure.NotFound,
            ObjectExists => RealtimeRegisterFailure.ObjectExists,
            InsufficientCredit => RealtimeRegisterFailure.InsufficientFunds,
            NoContract => RealtimeRegisterFailure.AccessDenied,
            UnsupportedTld => RealtimeRegisterFailure.TldNotSupported,
            AuthCodeInvalid => RealtimeRegisterFailure.AuthCodeInvalid,
            ObjectStatusProhibitsOperation => RealtimeRegisterFailure.StateConflict,
            ContactUpdateValidation => RealtimeRegisterFailure.ContactInvalid,
            BillableAcknowledgmentNeeded => RealtimeRegisterFailure.BillableAcknowledgmentNeeded,
            _ => RealtimeRegisterFailure.InvalidRequest,
        };
    }
}
