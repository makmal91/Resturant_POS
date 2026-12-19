namespace POSSystem.Domain;

/// <summary>Medical/pharmacy manufacturer or company master.</summary>
public class MedicineCompany : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public virtual Branch Branch { get; set; } = null!;
}

/// <summary>Medical/pharmacy generic (salt) name master.</summary>
public class MedicineGeneric : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public virtual Branch Branch { get; set; } = null!;
}
