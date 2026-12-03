using System.Net;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure.Mapping;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Infrastructure;

/// <summary>
/// The classification of a refusal: the status and the error type of the error page only, read by exact name, and the
/// error reader that never takes more than the type.
/// </summary>
public sealed class RealtimeRegisterFailuresTests
{
    /// <summary>Every documented 400 type the plugin acts on maps to its failure.</summary>
    /// <param name="type">The error type.</param>
    /// <param name="expected">The failure.</param>
    [Theory]
    [InlineData("ObjectExists", nameof(RealtimeRegisterFailure.ObjectExists))]
    [InlineData("InsufficientCreditException", nameof(RealtimeRegisterFailure.InsufficientFunds))]
    [InlineData("NoContractException", nameof(RealtimeRegisterFailure.AccessDenied))]
    [InlineData("UnsupportedTld", nameof(RealtimeRegisterFailure.TldNotSupported))]
    [InlineData("AuthCodeInvalidError", nameof(RealtimeRegisterFailure.AuthCodeInvalid))]
    [InlineData("ObjectStatusProhibitsOperation", nameof(RealtimeRegisterFailure.StateConflict))]
    [InlineData("ContactUpdateValidationError", nameof(RealtimeRegisterFailure.ContactInvalid))]
    [InlineData("BillableAcknowledgmentNeededException", nameof(RealtimeRegisterFailure.BillableAcknowledgmentNeeded))]
    [InlineData("ValidationError", nameof(RealtimeRegisterFailure.InvalidRequest))]
    [InlineData("DnsConfigurationException", nameof(RealtimeRegisterFailure.InvalidRequest))]
    public void Classify_DocumentedType_MapsToItsFailure(string type, string expected)
    {
        var error = new RealtimeRegisterError(HttpStatusCode.BadRequest, type);

        var failure = RealtimeRegisterFailures.Classify(error, false);

        Assert.Equal(expected, failure.ToString());
    }

    /// <summary>
    /// A missing object is not found only for a read; for a change it is an invalid request or unknown.
    /// </summary>
    [Fact]
    public void Classify_MissingObject_IsNotFoundOnlyForReads()
    {
        var missing = new RealtimeRegisterError(HttpStatusCode.BadRequest, "ObjectDoesNotExist");
        var gone = new RealtimeRegisterError(HttpStatusCode.NotFound, "ObjectDoesNotExist");

        Assert.Equal(RealtimeRegisterFailure.NotFound, RealtimeRegisterFailures.Classify(missing, true));
        Assert.Equal(RealtimeRegisterFailure.InvalidRequest, RealtimeRegisterFailures.Classify(missing, false));
        Assert.Equal(RealtimeRegisterFailure.NotFound, RealtimeRegisterFailures.Classify(gone, true));
        Assert.Null(RealtimeRegisterFailures.Classify(gone, false));
    }

    /// <summary>
    /// A refused key or customer is access denied; a status the API does not document is not classified.
    /// </summary>
    [Fact]
    public void Classify_Statuses_DeniedOrUnknown()
    {
        Assert.Equal(
            RealtimeRegisterFailure.AccessDenied,
            RealtimeRegisterFailures.Classify(new RealtimeRegisterError(HttpStatusCode.Unauthorized, null), false));
        Assert.Equal(
            RealtimeRegisterFailure.AccessDenied,
            RealtimeRegisterFailures.Classify(new RealtimeRegisterError(HttpStatusCode.Forbidden, null), false));
        Assert.Null(RealtimeRegisterFailures.Classify(new RealtimeRegisterError(HttpStatusCode.Conflict, null), false));
    }

    /// <summary>The type is matched exactly: another case is not the documented name.</summary>
    [Fact]
    public void Classify_TypeInAnotherCase_IsOnlyAnInvalidRequest()
    {
        var failure = RealtimeRegisterFailures.Classify(
            new RealtimeRegisterError(HttpStatusCode.BadRequest, "objectexists"),
            false);

        Assert.Equal(RealtimeRegisterFailure.InvalidRequest, failure);
    }

    /// <summary>The reader keeps a well formed type and drops a text that is not shaped like one.</summary>
    [Fact]
    public void Read_ErrorBodies_KeepsOnlyAWellFormedType()
    {
        var good = RealtimeRegisterErrorReader.Read(
            HttpStatusCode.BadRequest,
            "{\"type\":\"ObjectExists\",\"message\":\"echo of the request\"}");
        var odd = RealtimeRegisterErrorReader.Read(HttpStatusCode.BadRequest, "{\"type\":\"<script>\"}");
        var none = RealtimeRegisterErrorReader.Read(HttpStatusCode.BadRequest, "not json");

        Assert.Equal("ObjectExists", good.Type);
        Assert.Null(odd.Type);
        Assert.Null(none.Type);
    }
}
