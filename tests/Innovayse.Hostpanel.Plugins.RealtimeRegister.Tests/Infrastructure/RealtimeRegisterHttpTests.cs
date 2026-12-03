using System.Net;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Infrastructure;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Infrastructure;

/// <summary>
/// The HTTP layer: the header, the address of each environment, and the answers that leave the result unknown and so
/// must throw, the body never in the message.
/// </summary>
public sealed class RealtimeRegisterHttpTests
{
    /// <summary>A text in every scripted body, so a test can prove the body never reaches a message.</summary>
    private const string BodyMarker = "body-must-not-leak";

    /// <summary>The call every test sends.</summary>
    private static readonly RealtimeRegisterCall Call =
        new(RealtimeRegisterOperations.GetDomain, HttpMethod.Get, "/v2/domains/example.com", NotFoundIsAbsence: true);

    /// <summary>Builds the checked account.</summary>
    /// <param name="testMode">Whether the test environment was asked for.</param>
    /// <returns>The connection.</returns>
    private static RealtimeRegisterConnection ConnectionOf(bool testMode)
    {
        return RealtimeRegisterConnection.TryCreate(new RegistrarConnection(
                RealtimeRegisterHarness.Customer,
                RealtimeRegisterHarness.ApiKey,
                null,
                null,
                testMode))
            ?? throw new InvalidOperationException("The test account is not usable.");
    }

    /// <summary>Builds the HTTP layer over a handler, on a clock the test moves.</summary>
    /// <param name="handler">The handler.</param>
    /// <param name="time">The clock.</param>
    /// <returns>The HTTP layer.</returns>
    private static RealtimeRegisterHttp HttpOf(HttpMessageHandler handler, TimeProvider time)
    {
        return new RealtimeRegisterHttp(new FakeTransport(handler), RealtimeRegisterHarness.Deadline, time);
    }

    /// <summary>Each environment is reached on its own documented host, with the documented header.</summary>
    /// <param name="testMode">Whether the test environment was asked for.</param>
    /// <param name="host">The host it must reach.</param>
    [Theory]
    [InlineData(false, "api.yoursrs.com")]
    [InlineData(true, "api.yoursrs-ote.com")]
    public async Task SendAsync_Environment_ReachesItsHostWithTheApiKeyHeader(bool testMode, string host)
    {
        var handler = ScriptedHandler.Always(HttpStatusCode.OK, "{}");

        await HttpOf(handler, TimeProvider.System).SendAsync(ConnectionOf(testMode), Call, CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(host, request.Host);
        Assert.Equal("ApiKey " + RealtimeRegisterHarness.ApiKey, request.Authorization);
    }

    /// <summary>Rate limiting throws without the body, so the host retries.</summary>
    [Fact]
    public async Task SendAsync_TooManyRequests_ThrowsRateLimitedWithoutTheBody()
    {
        var handler = ScriptedHandler.Always(HttpStatusCode.TooManyRequests, BodyMarker);

        var thrown = await Assert.ThrowsAsync<RealtimeRegisterUnavailableException>(
            () => HttpOf(handler, TimeProvider.System).SendAsync(ConnectionOf(false), Call, CancellationToken.None));

        Assert.Equal(RealtimeRegisterUnavailableKind.RateLimited, thrown.Kind);
        Assert.DoesNotContain(BodyMarker, thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>A server error, a provider error among them, throws without the body.</summary>
    /// <param name="status">The status.</param>
    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task SendAsync_ServerError_ThrowsWithoutTheBody(HttpStatusCode status)
    {
        var handler = ScriptedHandler.Always(status, BodyMarker);

        var thrown = await Assert.ThrowsAsync<RealtimeRegisterUnavailableException>(
            () => HttpOf(handler, TimeProvider.System).SendAsync(ConnectionOf(false), Call, CancellationToken.None));

        Assert.Equal(RealtimeRegisterUnavailableKind.ServerError, thrown.Kind);
        Assert.DoesNotContain(BodyMarker, thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>An answer that does not arrive before the deadline throws a timeout.</summary>
    [Fact]
    public async Task SendAsync_NoAnswerBeforeTheDeadline_ThrowsTimeout()
    {
        var time = new FakeTimeProvider(RealtimeRegisterHarness.Now);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new ScriptedHandler(async (_, ct) =>
        {
            entered.SetResult();
            await Task.Delay(Timeout.Infinite, ct);
            return ScriptedHandler.Reply(HttpStatusCode.OK, "{}");
        });

        var pending = HttpOf(handler, time).SendAsync(ConnectionOf(false), Call, CancellationToken.None);
        await entered.Task;
        time.Advance(RealtimeRegisterHarness.Deadline);
        var thrown = await Assert.ThrowsAsync<RealtimeRegisterUnavailableException>(() => pending);

        Assert.Equal(RealtimeRegisterUnavailableKind.Timeout, thrown.Kind);
    }

    /// <summary>An answer from another host, as after a redirect, is not trusted.</summary>
    [Fact]
    public async Task SendAsync_AnswerFromAnotherHost_IsNotTrusted()
    {
        var handler = new ScriptedHandler((_, _) =>
        {
            var response = ScriptedHandler.Reply(HttpStatusCode.OK, "{}");
            response.RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://elsewhere.example.net/");
            return Task.FromResult(response);
        });

        await Assert.ThrowsAsync<RealtimeRegisterUnexpectedReplyException>(
            () => HttpOf(handler, TimeProvider.System).SendAsync(ConnectionOf(false), Call, CancellationToken.None));
    }
}
