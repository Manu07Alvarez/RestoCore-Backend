namespace RestoCore.Application.Features.Roles;

using System.Text;
using System.Text.RegularExpressions;
using RestoCore.Application.Common.Interfaces;

public static partial class RoleAccessHelper
{
    private static readonly HashSet<string> ProtectedSystemKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "owner",
        "super_admin"
    };

    public static bool IsProtectedSystemRole(string key) => ProtectedSystemKeys.Contains(key);

    public static Guid ResolveTargetTenantId(ITenantContext tenantContext, Guid? requestedTenantId, bool isSuperAdmin)
    {
        if (requestedTenantId.HasValue)
        {
            if (!isSuperAdmin && tenantContext.TenantId != requestedTenantId.Value)
            {
                throw new UnauthorizedAccessException("Cannot manage roles for a different restaurant tenant.");
            }

            return requestedTenantId.Value;
        }

        return tenantContext.TenantId
            ?? throw new InvalidOperationException("Tenant context is required. SuperAdmin must specify tenantId.");
    }

    public static string[] NormalizeAndValidatePermissions(IEnumerable<string>? permissions)
    {
        if (permissions == null)
        {
            return Array.Empty<string>();
        }

        var normalized = permissions
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim().ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var invalid = normalized.Where(p => !PermissionCatalog.ValidKeys.Contains(p)).ToArray();
        if (invalid.Length > 0)
        {
            throw new ArgumentException($"Unknown permission keys: {string.Join(", ", invalid)}");
        }

        return normalized;
    }

    public static string SlugifyRoleKey(string name)
    {
        var normalized = name.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) !=
                System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }

        var slug = NonAlnumRegex().Replace(sb.ToString(), "_").Trim('_');
        return string.IsNullOrWhiteSpace(slug) ? $"role_{Guid.NewGuid():N}"[..16] : slug;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlnumRegex();
}
