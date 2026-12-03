namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

/// <summary>Why a call was refused, decided from the HTTP status and the documented error type only.</summary>
internal enum RealtimeRegisterFailure
{
    /// <summary>The account holds no such domain, contact, zone or transfer.</summary>
    NotFound = 1,

    /// <summary>An object with the same name already exists (<c>ObjectExists</c>).</summary>
    ObjectExists = 2,

    /// <summary>The account has too little credit (<c>InsufficientCreditException</c>).</summary>
    InsufficientFunds = 3,

    /// <summary>
    /// The key is unknown or not allowed to do this (401 <c>AuthenticationError</c>, 403 <c>AuthorizationError</c>), or
    /// the account has no contract for the product (<c>NoContractException</c>).
    /// </summary>
    AccessDenied = 4,

    /// <summary>
    /// The request was rejected as invalid (<c>ValidationError</c>, <c>ConstraintViolationException</c>,
    /// <c>DnsConfigurationException</c> and the other documented 400 types the plugin has no closer meaning for).
    /// </summary>
    InvalidRequest = 5,

    /// <summary>A provider's rules do not allow the contact change (<c>ContactUpdateValidationError</c>).</summary>
    ContactInvalid = 6,

    /// <summary>
    /// The status of the object does not allow the operation (<c>ObjectStatusProhibitsOperation</c>).
    /// </summary>
    StateConflict = 7,

    /// <summary>The top level domain is not supported (<c>UnsupportedTld</c>).</summary>
    TldNotSupported = 8,

    /// <summary>The authorization code of a transfer was rejected (<c>AuthCodeInvalidError</c>).</summary>
    AuthCodeInvalid = 9,

    /// <summary>
    /// The operation costs extra and must be acknowledged with billables
    /// (<c>BillableAcknowledgmentNeededException</c>).
    /// The plugin never acknowledges a charge on the operator's behalf.
    /// </summary>
    BillableAcknowledgmentNeeded = 10,
}
