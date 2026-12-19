namespace POSSystem.Domain;

/// <summary>
/// Standard audit + tenant base for transactional and master entities.
/// SQL columns: CreatedAt, CreatedBy, UpdatedAt, UpdatedBy (plus Id, BusinessId, BranchId, IsDeleted).
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public int BranchId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Required. Set by DbContext audit on insert; never overwritten on update.</summary>
    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }
}
