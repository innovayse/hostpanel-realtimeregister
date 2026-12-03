using Innovayse.Hostpanel.Plugins.RealtimeRegister.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Application;

/// <summary>
/// Makes sure the contacts a domain will point at exist under the customer. The API keeps contacts as objects of their
/// own, referred to by a handle, so a registration, a transfer and a contact change first create them. A handle is
/// derived from the fields of the contact, so a second attempt finds the contact the first one made.
/// </summary>
internal sealed class RealtimeRegisterContactProvisioner
{
    /// <summary>The calls to Realtime Register.</summary>
    private readonly IRealtimeRegisterApi _api;

    /// <summary>Initializes a new instance of the <see cref="RealtimeRegisterContactProvisioner"/> class.</summary>
    /// <param name="api">The calls to Realtime Register.</param>
    public RealtimeRegisterContactProvisioner(IRealtimeRegisterApi api)
    {
        _api = api;
    }

    /// <summary>Creates every contact that does not exist yet.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="contacts">The contacts of the four roles.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The handles the domain points at, or the failure of the first contact the API refused. A contact that already
    /// exists is the one an earlier attempt made, because its handle stands for exactly these fields.
    /// </returns>
    public async Task<RealtimeRegisterReply<RealtimeRegisterContactHandles>> EnsureAsync(
        RealtimeRegisterConnection connection,
        RealtimeRegisterRoleContacts contacts,
        CancellationToken ct)
    {
        foreach (var contact in contacts.Distinct())
        {
            var reply = await _api.CreateContactAsync(connection, contact, ct);
            if (reply.Failure is { } failure and not RealtimeRegisterFailure.ObjectExists)
            {
                return RealtimeRegisterReply<RealtimeRegisterContactHandles>.Refused(failure);
            }
        }

        return RealtimeRegisterReply<RealtimeRegisterContactHandles>.Answered(contacts.Handles());
    }
}
