namespace Fashire.Shared.Domain;

/// <summary>Base type for all aggregate roots / entities with a Guid key.</summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
