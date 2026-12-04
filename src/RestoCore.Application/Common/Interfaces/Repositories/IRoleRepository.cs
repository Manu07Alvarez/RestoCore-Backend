namespace RestoCore.Application.Common.Interfaces.Repositories;

using RestoCore.Domain.Entities;

public interface IRoleRepository
{
    Task<IReadOnlyList<Role>> GetTemplatesAsync(CancellationToken cancellationToken = default);
    Task<Role?> GetTemplateByIdOrKeyAsync(Guid? templateId, string? templateKey, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Role>> GetRolesByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<Role?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Role>> GetByKeysAsync(Guid? tenantId, IEnumerable<string> keys, CancellationToken cancellationToken = default);
    Task<bool> KeyExistsAsync(Guid? tenantId, string key, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task<int> CountUsersWithRoleAsync(Guid tenantId, string roleKey, CancellationToken cancellationToken = default);
    void AddRole(Role role);
    void RemoveRole(Role role);
}
