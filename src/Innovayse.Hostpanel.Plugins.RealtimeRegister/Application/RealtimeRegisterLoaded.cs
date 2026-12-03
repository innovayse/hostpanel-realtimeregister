using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;

/// <summary>
/// What an operation reads from Realtime Register before it changes anything: the checked account, the checked domain
/// name and what the account holds for it, or the failure that stopped the read.
/// </summary>
/// <typeparam name="T">What was read.</typeparam>
internal sealed class RealtimeRegisterLoaded<T>
    where T : class
{
    /// <summary>The checked account, or null when the read failed.</summary>
    private readonly RealtimeRegisterConnection? _connection;

    /// <summary>The checked domain name, or null when the read failed.</summary>
    private readonly RealtimeRegisterDomainName? _name;

    /// <summary>What Realtime Register answered, or why the read was refused.</summary>
    private readonly RealtimeRegisterReply<T> _reply;

    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterLoaded{T}"/> class.</summary>
    /// <param name="connection">The checked account, or null.</param>
    /// <param name="name">The checked domain name, or null.</param>
    /// <param name="reply">What Realtime Register answered, or why the read was refused.</param>
    private RealtimeRegisterLoaded(
        RealtimeRegisterConnection? connection,
        RealtimeRegisterDomainName? name,
        RealtimeRegisterReply<T> reply)
    {
        _connection = connection;
        _name = name;
        _reply = reply;
    }

    /// <summary>Gets why the read failed, or null when it worked.</summary>
    public RealtimeRegisterFailure? Failure => _reply.Failure;

    /// <summary>Gets the checked account. Ask only after <see cref="Failure"/> turned out to be null.</summary>
    /// <exception cref="InvalidOperationException">The read failed.</exception>
    public RealtimeRegisterConnection Connection => _connection ?? throw NothingLoaded();

    /// <summary>Gets the checked domain name. Ask only after <see cref="Failure"/> turned out to be null.</summary>
    /// <exception cref="InvalidOperationException">The read failed.</exception>
    public RealtimeRegisterDomainName Name => _name ?? throw NothingLoaded();

    /// <summary>Gets what was read. Ask only after <see cref="Failure"/> turned out to be null.</summary>
    /// <exception cref="InvalidOperationException">The read failed.</exception>
    public T Value => _reply.Value;

    /// <summary>Builds the result of a read that worked.</summary>
    /// <param name="connection">The checked account.</param>
    /// <param name="name">The checked domain name.</param>
    /// <param name="value">What was read.</param>
    /// <returns>The result.</returns>
    public static RealtimeRegisterLoaded<T> Found(
        RealtimeRegisterConnection connection,
        RealtimeRegisterDomainName name,
        T value)
    {
        return new RealtimeRegisterLoaded<T>(connection, name, RealtimeRegisterReply<T>.Answered(value));
    }

    /// <summary>Builds the result of a read that failed.</summary>
    /// <param name="failure">Why it failed.</param>
    /// <returns>The result.</returns>
    public static RealtimeRegisterLoaded<T> Failed(RealtimeRegisterFailure failure)
    {
        return new RealtimeRegisterLoaded<T>(null, null, RealtimeRegisterReply<T>.Refused(failure));
    }

    /// <summary>Builds the exception for a member asked of a result that holds nothing.</summary>
    /// <returns>The exception.</returns>
    private static InvalidOperationException NothingLoaded()
    {
        return new InvalidOperationException("The read failed, so there is nothing loaded.");
    }
}
