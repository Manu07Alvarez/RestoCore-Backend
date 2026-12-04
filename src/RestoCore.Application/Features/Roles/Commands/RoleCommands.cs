namespace RestoCore.Application.Features.Roles.Commands;

using RestoCore.Application.Common.Interfaces;
using RestoCore.Application.Common.Interfaces.Repositories;
using RestoCore.Application.Common.Mediator;
using RestoCore.Application.Features.Roles.DTOs;
using RestoCore.Domain.Entities;

public record CreateRoleCommand(
    Guid? TargetTenantId,
    bool IsSuperAdmin,
    Guid? TemplateId,
    string? TemplateKey,
    string? Name,
    string? Description,
    string[]? Permissions
) : IRequest<RoleDto>;

public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, RoleDto>
{
    private readonly IRoleRepository _roleRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateRoleCommandHandler(
        IRoleRepository roleRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<RoleDto> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var tenantId = RoleAccessHelper.ResolveTargetTenantId(_tenantContext, request.TargetTenantId, request.IsSuperAdmin);

        Role? template = null;
        if (request.TemplateId.HasValue || !string.IsNullOrWhiteSpace(request.TemplateKey))
        {
            template = await _roleRepository.GetTemplateByIdOrKeyAsync(request.TemplateId, request.TemplateKey, cancellationToken)
                ?? throw new KeyNotFoundException("Requested role template was not found.");
        }

        var effectiveName = !string.IsNullOrWhiteSpace(request.Name)
            ? request.Name.Trim()
            : template?.Name;

        if (string.IsNullOrWhiteSpace(effectiveName))
        {
            throw new ArgumentException("Role name is required when no template is specified.");
        }

        var candidateKey = template != null && string.Equals(effectiveName, template.Name, StringComparison.OrdinalIgnoreCase)
            ? template.Key
            : RoleAccessHelper.SlugifyRoleKey(effectiveName);

        if (RoleAccessHelper.IsProtectedSystemRole(candidateKey))
        {
            throw new InvalidOperationException($"Role key '{candidateKey}' is reserved by the system.");
        }

        if (await _roleRepository.KeyExistsAsync(tenantId, candidateKey, null, cancellationToken))
        {
            throw new InvalidOperationException($"A role with key '{candidateKey}' already exists in this restaurant.");
        }

        var permissions = request.Permissions != null
            ? RoleAccessHelper.NormalizeAndValidatePermissions(request.Permissions)
            : (template?.Permissions ?? Array.Empty<string>()).ToArray();

        var role = new Role
        {
            TenantId = tenantId,
            Key = candidateKey,
            Name = effectiveName,
            Description = !string.IsNullOrWhiteSpace(request.Description) ? request.Description.Trim() : template?.Description,
            Permissions = permissions,
            IsSystem = false,
            IsTemplate = false,
            TemplateKey = template?.Key
        };

        _roleRepository.AddRole(role);
        await _unitOfWork.CommitAsync(cancellationToken);

        return RoleMapper.ToDto(role);
    }
}

public record UpdateRoleCommand(
    Guid RoleId,
    Guid? TargetTenantId,
    bool IsSuperAdmin,
    string? Name,
    string? Description,
    string[]? Permissions
) : IRequest<RoleDto>;

public class UpdateRoleCommandHandler : IRequestHandler<UpdateRoleCommand, RoleDto>
{
    private readonly IRoleRepository _roleRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateRoleCommandHandler(
        IRoleRepository roleRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<RoleDto> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var tenantId = RoleAccessHelper.ResolveTargetTenantId(_tenantContext, request.TargetTenantId, request.IsSuperAdmin);
        var role = await _roleRepository.GetByIdAsync(request.RoleId, cancellationToken);

        if (role == null || role.IsTemplate || role.TenantId != tenantId)
        {
            throw new KeyNotFoundException($"Role {request.RoleId} was not found.");
        }

        if (role.IsSystem || RoleAccessHelper.IsProtectedSystemRole(role.Key))
        {
            throw new InvalidOperationException($"System role '{role.Key}' is immutable and cannot be modified.");
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            role.Name = request.Name.Trim();
        }

        if (request.Description != null)
        {
            role.Description = request.Description.Trim();
        }

        if (request.Permissions != null)
        {
            role.Permissions = RoleAccessHelper.NormalizeAndValidatePermissions(request.Permissions);
        }

        await _unitOfWork.CommitAsync(cancellationToken);
        return RoleMapper.ToDto(role);
    }
}

public record DeleteRoleCommand(
    Guid RoleId,
    Guid? TargetTenantId,
    bool IsSuperAdmin
) : IRequest<bool>;

public class DeleteRoleCommandHandler : IRequestHandler<DeleteRoleCommand, bool>
{
    private readonly IRoleRepository _roleRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteRoleCommandHandler(
        IRoleRepository roleRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        var tenantId = RoleAccessHelper.ResolveTargetTenantId(_tenantContext, request.TargetTenantId, request.IsSuperAdmin);
        var role = await _roleRepository.GetByIdAsync(request.RoleId, cancellationToken);

        if (role == null || role.IsTemplate || role.TenantId != tenantId)
        {
            throw new KeyNotFoundException($"Role {request.RoleId} was not found.");
        }

        if (role.IsSystem || RoleAccessHelper.IsProtectedSystemRole(role.Key))
        {
            throw new InvalidOperationException($"System role '{role.Key}' cannot be deleted.");
        }

        var assignedCount = await _roleRepository.CountUsersWithRoleAsync(tenantId, role.Key, cancellationToken);
        if (assignedCount > 0)
        {
            throw new InvalidOperationException(
                $"Cannot delete role '{role.Name}' because {assignedCount} staff member(s) are still assigned to it.");
        }

        _roleRepository.RemoveRole(role);
        await _unitOfWork.CommitAsync(cancellationToken);
        return true;
    }
}

public record CreateRoleTemplateCommand(
    string Name,
    string? Key,
    string? Description,
    string[]? Permissions
) : IRequest<RoleDto>;

public class CreateRoleTemplateCommandHandler : IRequestHandler<CreateRoleTemplateCommand, RoleDto>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateRoleTemplateCommandHandler(IRoleRepository roleRepository, IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<RoleDto> Handle(CreateRoleTemplateCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ArgumentException("Template name is required.");
        }

        var key = !string.IsNullOrWhiteSpace(request.Key)
            ? RoleAccessHelper.SlugifyRoleKey(request.Key)
            : RoleAccessHelper.SlugifyRoleKey(request.Name);

        if (RoleAccessHelper.IsProtectedSystemRole(key))
        {
            throw new InvalidOperationException($"Key '{key}' is reserved for system roles.");
        }

        if (await _roleRepository.KeyExistsAsync(null, key, null, cancellationToken))
        {
            throw new InvalidOperationException($"A global role template with key '{key}' already exists.");
        }

        var template = new Role
        {
            TenantId = null,
            Key = key,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            Permissions = RoleAccessHelper.NormalizeAndValidatePermissions(request.Permissions),
            IsSystem = false,
            IsTemplate = true,
            TemplateKey = key
        };

        _roleRepository.AddRole(template);
        await _unitOfWork.CommitAsync(cancellationToken);

        return RoleMapper.ToDto(template);
    }
}

public record UpdateRoleTemplateCommand(
    Guid TemplateId,
    string? Name,
    string? Description,
    string[]? Permissions
) : IRequest<RoleDto>;

public class UpdateRoleTemplateCommandHandler : IRequestHandler<UpdateRoleTemplateCommand, RoleDto>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateRoleTemplateCommandHandler(IRoleRepository roleRepository, IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<RoleDto> Handle(UpdateRoleTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = await _roleRepository.GetByIdAsync(request.TemplateId, cancellationToken);
        if (template == null || !template.IsTemplate || template.TenantId != null)
        {
            throw new KeyNotFoundException($"Role template {request.TemplateId} was not found.");
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            template.Name = request.Name.Trim();
        }

        if (request.Description != null)
        {
            template.Description = request.Description.Trim();
        }

        if (request.Permissions != null)
        {
            template.Permissions = RoleAccessHelper.NormalizeAndValidatePermissions(request.Permissions);
        }

        await _unitOfWork.CommitAsync(cancellationToken);
        return RoleMapper.ToDto(template);
    }
}

public record UpdateStaffRolesCommand(
    Guid UserId,
    Guid? TargetTenantId,
    bool IsSuperAdmin,
    string[] Roles,
    string? PrimaryRole
) : IRequest<StaffRolesDto>;

public class UpdateStaffRolesCommandHandler : IRequestHandler<UpdateStaffRolesCommand, StaffRolesDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateStaffRolesCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<StaffRolesDto> Handle(UpdateStaffRolesCommand request, CancellationToken cancellationToken)
    {
        var tenantId = RoleAccessHelper.ResolveTargetTenantId(_tenantContext, request.TargetTenantId, request.IsSuperAdmin);
        var user = await _userRepository.GetUserByIdAsync(request.UserId, cancellationToken);

        if (user == null || user.TenantId != tenantId)
        {
            throw new KeyNotFoundException($"Staff user {request.UserId} was not found for current tenant.");
        }

        var normalizedRoles = (request.Roles ?? Array.Empty<string>())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim().ToLowerInvariant())
            .Distinct()
            .ToArray();

        if (normalizedRoles.Length == 0)
        {
            throw new ArgumentException("At least one role must be assigned.");
        }

        var matchedRoles = await _roleRepository.GetByKeysAsync(tenantId, normalizedRoles, cancellationToken);
        var foundKeys = matchedRoles.Select(r => r.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = normalizedRoles.Where(k => !foundKeys.Contains(k) && !RoleAccessHelper.IsProtectedSystemRole(k)).ToArray();

        if (missing.Length > 0)
        {
            throw new ArgumentException($"Invalid or undefined role keys: {string.Join(", ", missing)}");
        }

        user.Roles = normalizedRoles;
        user.PrimaryRole = !string.IsNullOrWhiteSpace(request.PrimaryRole) && normalizedRoles.Contains(request.PrimaryRole.Trim().ToLowerInvariant())
            ? request.PrimaryRole.Trim().ToLowerInvariant()
            : normalizedRoles[0];

        await _unitOfWork.CommitAsync(cancellationToken);

        var effectivePermissions = matchedRoles
            .SelectMany(r => r.Permissions)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new StaffRolesDto(
            user.Id,
            user.Email,
            user.Name,
            user.PrimaryRole,
            user.Roles,
            effectivePermissions
        );
    }
}
