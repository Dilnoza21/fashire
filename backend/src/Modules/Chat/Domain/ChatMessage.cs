using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fashire.Modules.Chat.Domain;

public class ChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Guid SenderId { get; set; }
    public Guid ReceiverId { get; set; }
    public string Content { get; set; } = "";
    /// <summary>Blocked messages are stored (for the admin journal) but never delivered to the receiver.</summary>
    public bool IsBlocked { get; set; }
    public string? BlockReason { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}

internal sealed class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> b)
    {
        b.ToTable("chat_messages");
        b.Property(x => x.Content).HasMaxLength(2000);
        b.Property(x => x.BlockReason).HasMaxLength(200);
        b.HasIndex(x => new { x.OrderId, x.SentAt });
        b.HasIndex(x => new { x.IsBlocked, x.SentAt });
    }
}
