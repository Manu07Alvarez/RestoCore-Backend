namespace RestoCore.Application.Features.Roles.DTOs;

using RestoCore.Domain.Entities;

public record RoleDto(
    Guid Id,
    Guid? TenantId,
    string Key,
    string Name,
    string? Description,
    string[] Permissions,
    string[] ViewPermissions,
    string[] ActionPermissions,
    bool IsSystem,
    bool IsTemplate,
    string? TemplateKey
);

public record StaffRolesDto(
    Guid UserId,
    string Email,
    string Name,
    string PrimaryRole,
    string[] Roles,
    string[] EffectivePermissions
);

public static class RoleMapper
{
    private static readonly IReadOnlySet<string> ViewKeys = PermissionCatalog.All
        .Where(p => p.Category == "view")
        .Select(p => p.Key)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlySet<string> ActionKeys = PermissionCatalog.All
        .Where(p => p.Category == "action")
        .Select(p => p.Key)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public static RoleDto ToDto(Role role)
    {
        var perms = role.Permissions ?? Array.Empty<string>();
        return new RoleDto(
            role.Id,
            role.TenantId,
            role.Key,
            role.Name,
            role.Description,
            perms,
            perms.Where(p => ViewKeys.Contains(p)).ToArray(),
            perms.Where(p => ActionKeys.Contains(p)).ToArray(),
            role.IsSystem,
            role.IsTemplate,
            role.TemplateKey
        );
    }
}
