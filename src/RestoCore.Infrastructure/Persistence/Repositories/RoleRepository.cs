namespace RestoCore.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using RestoCore.Application.Common.Interfaces.Repositories;
using RestoCore.Domain.Entities;

public class RoleRepository : IRoleRepository
{
    private readonly ApplicationDbContext _context;

    public RoleRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Role>> GetTemplatesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Roles
            .IgnoreQueryFilters()
            .Where(r => r.IsTemplate && r.TenantId == null)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Role?> GetTemplateByIdOrKeyAsync(Guid? templateId, string? templateKey, CancellationToken cancellationToken = default)
    {
        var query = _context.Roles
            .IgnoreQueryFilters()
            .Where(r => r.IsTemplate && r.TenantId == null);

        if (templateId.HasValue)
        {
            return await query.FirstOrDefaultAsync(r => r.Id == templateId.Value, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(templateKey))
        {
            var normalized = templateKey.Trim().ToLowerInvariant();
            return await query.FirstOrDefaultAsync(r => r.Key == normalized, cancellationToken);
        }

        return null;
    }

    public async Task<IReadOnlyList<Role>> GetRolesByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Roles
            .IgnoreQueryFilters()
            .Where(r => !r.IsTemplate && r.TenantId == tenantId)
            .OrderByDescending(r => r.IsSystem)
            .ThenBy(r => r.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Role?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Roles
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Role>> GetByKeysAsync(Guid? tenantId, IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        var normalizedKeys = keys
            .Where(k => !string.IsNullOrWhiteSpace(k))
            .Select(k => k.Trim().ToLowerInvariant())
            .Distinct()
            .ToArray();

        if (normalizedKeys.Length == 0)
        {
            return Array.Empty<Role>();
        }

        return await _context.Roles
            .IgnoreQueryFilters()
            .Where(r => normalizedKeys.Contains(r.Key) &&
                        ((tenantId.HasValue && r.TenantId == tenantId.Value && !r.IsTemplate) ||
                         (r.IsTemplate && r.TenantId == null)))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> KeyExistsAsync(Guid? tenantId, string key, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalizedKey = key.Trim().ToLowerInvariant();
        return await _context.Roles
            .IgnoreQueryFilters()
            .AnyAsync(r =>
                r.TenantId == tenantId &&
                r.Key == normalizedKey &&
                (!excludeId.HasValue || r.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task<int> CountUsersWithRoleAsync(Guid tenantId, string roleKey, CancellationToken cancellationToken = default)
    {
        var normalizedKey = roleKey.Trim().ToLowerInvariant();
        return await _context.Users
            .IgnoreQueryFilters()
            .CountAsync(u =>
                u.TenantId == tenantId &&
                (u.PrimaryRole == normalizedKey || u.Roles.Contains(normalizedKey)),
                cancellationToken);
    }

    public void AddRole(Role role)
    {
        role.Key = role.Key.Trim().ToLowerInvariant();
        _context.Roles.Add(role);
    }

    public void RemoveRole(Role role)
    {
        _context.Roles.Remove(role);
    }
}
