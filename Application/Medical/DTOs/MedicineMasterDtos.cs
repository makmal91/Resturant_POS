namespace POSSystem.Application.Medical.DTOs;

public class MedicineMasterDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
}

public class SaveMedicineMasterDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public int BusinessId { get; set; }
    public int BranchId { get; set; }
}
