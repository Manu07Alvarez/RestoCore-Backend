namespace RestoCore.Application.Features.Roles.Queries;

using RestoCore.Application.Common.Interfaces;
using RestoCore.Application.Common.Interfaces.Repositories;
using RestoCore.Application.Common.Mediator;
using RestoCore.Application.Features.Roles.DTOs;

public record GetRoleTemplatesQuery : IRequest<IReadOnlyList<RoleDto>>;

public class GetRoleTemplatesQueryHandler : IRequestHandler<GetRoleTemplatesQuery, IReadOnlyList<RoleDto>>
{
    private readonly IRoleRepository _roleRepository;

    public GetRoleTemplatesQueryHandler(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    public async Task<IReadOnlyList<RoleDto>> Handle(GetRoleTemplatesQuery request, CancellationToken cancellationToken)
    {
        var templates = await _roleRepository.GetTemplatesAsync(cancellationToken);
        return templates.Select(RoleMapper.ToDto).ToList();
    }
}

public record GetRolesQuery(Guid? TargetTenantId, bool IsSuperAdmin) : IRequest<IReadOnlyList<RoleDto>>;

public class GetRolesQueryHandler : IRequestHandler<GetRolesQuery, IReadOnlyList<RoleDto>>
{
    private readonly IRoleRepository _roleRepository;
    private readonly ITenantContext _tenantContext;

    public GetRolesQueryHandler(IRoleRepository roleRepository, ITenantContext tenantContext)
    {
        _roleRepository = roleRepository;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<RoleDto>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
    {
        var tenantId = RoleAccessHelper.ResolveTargetTenantId(_tenantContext, request.TargetTenantId, request.IsSuperAdmin);
        var roles = await _roleRepository.GetRolesByTenantAsync(tenantId, cancellationToken);
        return roles.Select(RoleMapper.ToDto).ToList();
    }
}

public record GetRoleByIdQuery(Guid RoleId, Guid? TargetTenantId, bool IsSuperAdmin) : IRequest<RoleDto>;

public class GetRoleByIdQueryHandler : IRequestHandler<GetRoleByIdQuery, RoleDto>
{
    private readonly IRoleRepository _roleRepository;
    private readonly ITenantContext _tenantContext;

    public GetRoleByIdQueryHandler(IRoleRepository roleRepository, ITenantContext tenantContext)
    {
        _roleRepository = roleRepository;
        _tenantContext = tenantContext;
    }

    public async Task<RoleDto> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        var tenantId = RoleAccessHelper.ResolveTargetTenantId(_tenantContext, request.TargetTenantId, request.IsSuperAdmin);
        var role = await _roleRepository.GetByIdAsync(request.RoleId, cancellationToken);
        if (role == null || role.IsTemplate || role.TenantId != tenantId)
        {
            throw new KeyNotFoundException($"Role {request.RoleId} was not found.");
        }

        return RoleMapper.ToDto(role);
    }
}

public record GetStaffRolesQuery(Guid UserId, Guid? TargetTenantId, bool IsSuperAdmin) : IRequest<StaffRolesDto>;

public class GetStaffRolesQueryHandler : IRequestHandler<GetStaffRolesQuery, StaffRolesDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly ITenantContext _tenantContext;

    public GetStaffRolesQueryHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        ITenantContext tenantContext)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _tenantContext = tenantContext;
    }

    public async Task<StaffRolesDto> Handle(GetStaffRolesQuery request, CancellationToken cancellationToken)
    {
        var tenantId = RoleAccessHelper.ResolveTargetTenantId(_tenantContext, request.TargetTenantId, request.IsSuperAdmin);
        var user = await _userRepository.GetUserByIdAsync(request.UserId, cancellationToken);
        if (user == null || user.TenantId != tenantId)
        {
            throw new KeyNotFoundException($"Staff user {request.UserId} was not found for current tenant.");
        }

        var roleKeys = user.Roles.Length > 0
            ? user.Roles
            : new[] { user.PrimaryRole };

        var matchedRoles = await _roleRepository.GetByKeysAsync(tenantId, roleKeys, cancellationToken);
        var effectivePermissions = matchedRoles
            .SelectMany(r => r.Permissions)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new StaffRolesDto(
            user.Id,
            user.Email,
            user.Name,
            user.PrimaryRole,
            roleKeys,
            effectivePermissions
        );
    }
}
