using Fashire.Modules.Chat.Domain;
using Fashire.Modules.Contracts.Domain;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Jobs.Domain;
using Fashire.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Chat.Services;

public sealed record SendMessageRequest(Guid OrderId, Guid? ReceiverId, string Content);

public sealed record ChatMessageDto(Guid Id, Guid OrderId, Guid SenderId, Guid ReceiverId, string Content, bool IsBlocked,
    string? BlockReason, DateTime SentAt);

public sealed record SendMessageResult(ChatMessageDto Message, bool Delivered, string? Warning, int ViolationCount, DateTime? MutedUntil);

public sealed record ConversationDto(Guid OrderId, string OrderTitle, Guid PeerId, string PeerName, string? LastMessage, DateTime? LastMessageAt);

public sealed record BlockedMessageDto(Guid Id, Guid OrderId, string OrderTitle, Guid SenderId, string SenderName, string SenderPhone,
    int SenderViolationCount, Guid ReceiverId, string Content, string? BlockReason, DateTime SentAt);

public sealed class ChatService(DbContext db)
{
    public const int MaxLength = 2000;

    /// <summary>
    /// Sends a message inside an order's chat. Every message passes the Anti-Leak filter (until the escrow contract between the
    /// two parties is Approved). Blocked messages are stored with IsBlocked = true, never delivered, and count as a violation;
    /// every 3rd violation mutes the sender for 24 hours.
    /// </summary>
    public async Task<Result<SendMessageResult>> SendAsync(Guid senderId, SendMessageRequest req, CancellationToken ct)
    {
        var content = req.Content?.Trim() ?? "";
        if (content.Length == 0) return Error.Validation("empty_message", "Xabar bo'sh");
        if (content.Length > MaxLength) return Error.Validation("message_too_long", $"Xabar {MaxLength} belgidan oshmasin");

        var sender = await db.Set<User>().FirstOrDefaultAsync(u => u.Id == senderId, ct);
        if (sender is null) return Error.NotFound("Foydalanuvchi");
        var now = DateTime.UtcNow;
        if (sender.IsMuted(now))
            return new Error("chat_muted", $"Qoidabuzarliklar uchun chat {sender.IsChatMutedUntil:yyyy-MM-dd HH:mm} (UTC) gacha bloklangan", ErrorKind.Forbidden);

        var peer = await ResolvePeerAsync(senderId, req.OrderId, req.ReceiverId, ct);
        if (peer.IsFailure) return peer.Error!;
        var receiverId = peer.Value;

        var message = new ChatMessage { OrderId = req.OrderId, SenderId = senderId, ReceiverId = receiverId, Content = content, SentAt = now };
        var check = await IsFilterActiveAsync(req.OrderId, senderId, receiverId, ct) ? AntiLeakFilter.Check(content) : AntiLeakResult.Clean;

        string? warning = null;
        if (check.IsBlocked)
        {
            message.IsBlocked = true;
            message.BlockReason = check.Rule;
            var muted = sender.RegisterViolation(now);
            warning = muted
                ? $"{check.Reason}. {User.MaxViolationsBeforeMute}-qoidabuzarlik: chat 24 soatga bloklandi."
                : $"{check.Reason}. Ogohlantirish {sender.ViolationCount % User.MaxViolationsBeforeMute}/{User.MaxViolationsBeforeMute}: " +
                  "keyingi qoidabuzarliklarda chat 24 soatga bloklanadi.";
        }

        db.Add(message);
        await db.SaveChangesAsync(ct);
        return new SendMessageResult(ToDto(message), !message.IsBlocked, warning, sender.ViolationCount, sender.IsChatMutedUntil);
    }

    /// <summary>Messages between the caller and a peer within an order. Blocked messages are visible only to their sender.</summary>
    public async Task<Result<List<ChatMessageDto>>> GetConversationAsync(Guid userId, bool isAdmin, Guid orderId, Guid? peerId, CancellationToken ct)
    {
        var q = db.Set<ChatMessage>().AsNoTracking().Where(m => m.OrderId == orderId);
        if (isAdmin)
        {
            if (peerId is { } p) q = q.Where(m => m.SenderId == p || m.ReceiverId == p);
        }
        else
        {
            var access = await ResolvePeerAsync(userId, orderId, peerId, ct);
            if (access.IsFailure) return access.Error!;
            var peer = access.Value;
            q = q.Where(m => (m.SenderId == userId && m.ReceiverId == peer) || (m.SenderId == peer && m.ReceiverId == userId && !m.IsBlocked));
        }
        return (await q.OrderBy(m => m.SentAt).Take(500).ToListAsync(ct)).Select(ToDto).ToList();
    }

    public async Task<List<ConversationDto>> GetConversationsAsync(Guid userId, CancellationToken ct)
    {
        // Designers: every order they applied to. Clients: every designer who applied to their orders.
        var pairs = await db.Set<Proposal>().AsNoTracking()
            .Where(p => p.DesignerId == userId || p.Order.ClientId == userId)
            .Select(p => new { p.OrderId, p.Order.Title, PeerId = p.DesignerId == userId ? p.Order.ClientId : p.DesignerId })
            .ToListAsync(ct);
        var peerIds = pairs.Select(p => p.PeerId).Distinct().ToList();
        var names = await db.Set<User>().Where(u => peerIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName, ct);
        var orderIds = pairs.Select(p => p.OrderId).Distinct().ToList();
        var messages = await db.Set<ChatMessage>().AsNoTracking()
            .Where(m => orderIds.Contains(m.OrderId) && (m.SenderId == userId || (m.ReceiverId == userId && !m.IsBlocked)))
            .ToListAsync(ct);

        return pairs.Select(p =>
        {
            var last = messages.Where(m => m.OrderId == p.OrderId && (m.SenderId == p.PeerId || m.ReceiverId == p.PeerId))
                .MaxBy(m => m.SentAt);
            return new ConversationDto(p.OrderId, p.Title, p.PeerId, names.GetValueOrDefault(p.PeerId, ""), last?.Content, last?.SentAt);
        }).OrderByDescending(c => c.LastMessageAt ?? DateTime.MinValue).ToList();
    }

    public async Task<List<BlockedMessageDto>> GetBlockedJournalAsync(int take, CancellationToken ct)
    {
        var rows = await db.Set<ChatMessage>().AsNoTracking().Where(m => m.IsBlocked).OrderByDescending(m => m.SentAt).Take(take)
            .Select(m => new
            {
                M = m,
                Order = db.Set<Order>().Where(o => o.Id == m.OrderId).Select(o => o.Title).FirstOrDefault(),
                Sender = db.Set<User>().Where(u => u.Id == m.SenderId).Select(u => new { u.FullName, u.PhoneNumber, u.ViolationCount }).First(),
            }).ToListAsync(ct);
        return rows.Select(r => new BlockedMessageDto(r.M.Id, r.M.OrderId, r.Order ?? "", r.M.SenderId, r.Sender.FullName, r.Sender.PhoneNumber,
            r.Sender.ViolationCount, r.M.ReceiverId, r.M.Content, r.M.BlockReason, r.M.SentAt)).ToList();
    }

    /// <summary>Who may talk to whom: the order's client ↔ any designer who sent a proposal to that order.</summary>
    private async Task<Result<Guid>> ResolvePeerAsync(Guid userId, Guid orderId, Guid? requestedPeer, CancellationToken ct)
    {
        var order = await db.Set<Order>().AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null) return Error.NotFound("Buyurtma");

        if (order.ClientId == userId)
        {
            if (requestedPeer is null) return Error.Validation("receiver_required", "Qabul qiluvchi dizaynerni tanlang");
            var applied = await db.Set<Proposal>().AnyAsync(p => p.OrderId == orderId && p.DesignerId == requestedPeer, ct);
            return applied ? requestedPeer.Value : Error.Forbidden("Bu dizayner buyurtmaga ariza yubormagan");
        }

        var isApplicant = await db.Set<Proposal>().AnyAsync(p => p.OrderId == orderId && p.DesignerId == userId, ct);
        if (!isApplicant) return Error.Forbidden("Chat faqat ariza yuborilgandan keyin ochiladi");
        if (requestedPeer is not null && requestedPeer != order.ClientId) return Error.Forbidden();
        return order.ClientId;
    }

    /// <summary>Anti-Leak is active until the escrow contract between these two users is Approved (deal completed and paid).</summary>
    private async Task<bool> IsFilterActiveAsync(Guid orderId, Guid a, Guid b, CancellationToken ct) =>
        !await db.Set<Contract>().AnyAsync(c => c.OrderId == orderId && c.Status == ContractStatus.Approved &&
                                                ((c.ClientId == a && c.DesignerId == b) || (c.ClientId == b && c.DesignerId == a)), ct);

    public static ChatMessageDto ToDto(ChatMessage m) =>
        new(m.Id, m.OrderId, m.SenderId, m.ReceiverId, m.Content, m.IsBlocked, m.BlockReason, m.SentAt);
}
