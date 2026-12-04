namespace RestoCore.Domain.Entities;

using RestoCore.Domain.Common;

/// <summary>
/// Represents a global role template (TenantId == null, IsTemplate == true)
/// or a tenant-scoped role with customizable view and action permissions.
/// </summary>
public class Role : BaseEntity
{
    public Guid? TenantId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string[] Permissions { get; set; } = Array.Empty<string>();
    public bool IsSystem { get; set; }
    public bool IsTemplate { get; set; }
    public string? TemplateKey { get; set; }

    public Tenant? Tenant { get; set; }
}
