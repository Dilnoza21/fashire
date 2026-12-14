using Fashire.Host.Api.Infrastructure;
using Fashire.Modules.Chat.Services;
using Fashire.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Fashire.Host.Api.Hubs;

/// <summary>
/// Real-time chat at /hubs/chat. Connect with ?access_token=JWT.
/// Client → server: SendMessage({orderId, receiverId?, content}), Typing(orderId, receiverId).
/// Server → client: "ReceiveMessage"(message), "MessageSent"(result), "MessageBlocked"(result), "Typing"({orderId, userId}).
/// </summary>
[Authorize]
public sealed class ChatHub(ChatService chat, ChatNotifier notifier, ICurrentUser currentUser) : Hub
{
    public async Task<SendMessageResult> SendMessage(SendMessageRequest request)
    {
        var result = await chat.SendAsync(currentUser.Id, request, Context.ConnectionAborted);
        if (result.IsFailure) throw new HubException(result.Error!.Message);
        await notifier.NotifyAsync(currentUser.Id, result.Value!, Context.ConnectionAborted);
        return result.Value!;
    }

    public Task Typing(Guid orderId, Guid receiverId) =>
        Clients.User(receiverId.ToString()).SendAsync("Typing", new { orderId, userId = currentUser.Id });
}

/// <summary>Pushes chat events to connected users (used by both the hub and the REST fallback).</summary>
public sealed class ChatNotifier(IHubContext<ChatHub> hub)
{
    public async Task NotifyAsync(Guid senderId, SendMessageResult result, CancellationToken ct)
    {
        if (result.Delivered)
        {
            await hub.Clients.User(result.Message.ReceiverId.ToString()).SendAsync("ReceiveMessage", result.Message, ct);
            await hub.Clients.User(senderId.ToString()).SendAsync("MessageSent", result, ct);
        }
        else
        {
            await hub.Clients.User(senderId.ToString()).SendAsync("MessageBlocked", result, ct);
        }
    }
}
