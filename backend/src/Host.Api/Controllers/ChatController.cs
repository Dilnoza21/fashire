using Fashire.Host.Api.Hubs;
using Fashire.Host.Api.Infrastructure;
using Fashire.Modules.Chat.Services;
using Fashire.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fashire.Host.Api.Controllers;

[ApiController]
[Route("api/chat")]
[Authorize]
[Tags("5. Chat (Anti-Leak)")]
public sealed class ChatController(ChatService chat, ChatNotifier notifier, ICurrentUser me) : ControllerBase
{
    [HttpGet("conversations")]
    public Task<List<ConversationDto>> Conversations(CancellationToken ct) => chat.GetConversationsAsync(me.Id, ct);

    /// <summary>History with a peer inside an order (client must pass peerId = designer).</summary>
    [HttpGet("{orderId:guid}/messages")]
    public async Task<ActionResult> Messages(Guid orderId, [FromQuery] Guid? peerId, CancellationToken ct) =>
        (await chat.GetConversationAsync(me.Id, me.IsAdmin, orderId, peerId, ct)).ToActionResult();

    /// <summary>REST fallback for sending (same Anti-Leak rules as the SignalR hub; also pushes via SignalR).</summary>
    [HttpPost("messages"), Authorize(Roles = $"{Roles.Client},{Roles.Designer}")]
    public async Task<ActionResult> Send(SendMessageRequest req, CancellationToken ct)
    {
        var result = await chat.SendAsync(me.Id, req, ct);
        if (result.IsSuccess) await notifier.NotifyAsync(me.Id, result.Value!, ct);
        return result.ToActionResult();
    }
}
