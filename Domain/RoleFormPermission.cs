namespace POSSystem.Domain;

public class RoleFormPermission
{
    public int Id { get; set; }
    public int RoleId { get; set; }
    public int FormId { get; set; }
    public bool CanView { get; set; }
    public bool CanCreate { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }

    public virtual Role Role { get; set; } = null!;
    public virtual ModuleForm Form { get; set; } = null!;
}
