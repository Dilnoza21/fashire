using Fashire.Modules.AiAssistant;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Portfolio.Domain;
using Fashire.Shared.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Portfolio.Handlers;

/// <summary>Observer: every approved escrow contract becomes a "Tasdiqlangan amaliy ish" in the designer's portfolio.</summary>
public sealed class AddVerifiedWorkHandler(DbContext db) : INotificationHandler<ContractApprovedEvent>
{
    public const int SkillPointsPerVerifiedWork = 10;

    public async Task Handle(ContractApprovedEvent e, CancellationToken ct)
    {
        var alreadyAdded = db.ChangeTracker.Entries<PortfolioItem>().Any(x => x.Entity.SourceContractId == e.ContractId)
                           || await db.Set<PortfolioItem>().AnyAsync(p => p.SourceContractId == e.ContractId, ct);
        if (alreadyAdded) return;

        var item = new PortfolioItem
        {
            DesignerId = e.DesignerId,
            Title = e.OrderTitle,
            Description = $"Platformada bajarilgan amaliy ish. Bitim summasi: {e.TotalAmount:N0} so'm.",
            ImageUrl = e.PreviewUrl ?? "",
            AiTags = e.Tags.ToList(),
            IsVerifiedWork = true,
            SourceContractId = e.ContractId,
            AiSource = "contract",
            PerceptualHash = e.PerceptualHash,
        };
        // The order title + tags describe the verified work; it counts 2× in the designer's style summary.
        item.SetStyle(KeywordAiAssistant.InferStyle(e.OrderTitle, e.Tags));
        db.Add(item);

        var profile = await db.Set<DesignerProfile>().FirstAsync(p => p.UserId == e.DesignerId, ct);
        profile.CompletedOrdersCount++;
        profile.SkillScore += SkillPointsPerVerifiedWork;
    }
}
