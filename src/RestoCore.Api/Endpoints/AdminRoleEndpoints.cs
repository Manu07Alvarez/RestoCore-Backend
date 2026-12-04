namespace RestoCore.Api.Endpoints;

using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using RestoCore.Application.Common.Mediator;
using RestoCore.Application.Features.Roles;
using RestoCore.Application.Features.Roles.Commands;
using RestoCore.Application.Features.Roles.DTOs;
using RestoCore.Application.Features.Roles.Queries;

public static class AdminRoleEndpoints
{
    public static IEndpointRouteBuilder MapAdminRoleEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. Master Permission Catalog (view vs action)
        app.MapGet("/api/v1/admin/permissions", () =>
        {
            return Results.Ok(new
            {
                permissions = PermissionCatalog.All,
                viewPermissions = PermissionCatalog.All.Where(p => p.Category == "view").ToList(),
                actionPermissions = PermissionCatalog.All.Where(p => p.Category == "action").ToList()
            });
        })
        .RequireAuthorization("ManageRoles")
        .WithTags("Admin - Roles & Permissions")
        .WithName("GetMasterPermissions")
        .Produces(StatusCodes.Status200OK);

        // 2. Role Templates (Readable by Owner & SuperAdmin; Writable by SuperAdmin only)
        var templatesGroup = app.MapGroup("/api/v1/admin/role-templates")
            .WithTags("Admin - Role Templates");

        templatesGroup.MapGet("/", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetRoleTemplatesQuery(), ct);
            return Results.Ok(result);
        })
        .RequireAuthorization("ManageRoles")
        .WithName("GetRoleTemplates")
        .Produces<IReadOnlyList<RoleDto>>(StatusCodes.Status200OK);

        templatesGroup.MapPost("/", async (
            [FromBody] CreateRoleTemplateRequest request,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(
                new CreateRoleTemplateCommand(request.Name, request.Key, request.Description, request.Permissions),
                ct);
            return Results.Created($"/api/v1/admin/role-templates/{result.Id}", result);
        })
        .RequireAuthorization("SuperAdminOnly")
        .WithName("CreateRoleTemplate")
        .Produces<RoleDto>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status409Conflict);

        templatesGroup.MapPatch("/{id:guid}", async (
            Guid id,
            [FromBody] UpdateRoleRequest request,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(
                new UpdateRoleTemplateCommand(id, request.Name, request.Description, request.Permissions),
                ct);
            return Results.Ok(result);
        })
        .RequireAuthorization("SuperAdminOnly")
        .WithName("UpdateRoleTemplate")
        .Produces<RoleDto>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);

        // 3. Tenant Roles CRUD (Owner within own tenant; SuperAdmin optionally via ?tenantId=)
        var rolesGroup = app.MapGroup("/api/v1/admin/roles")
            .RequireAuthorization("ManageRoles")
            .WithTags("Admin - Roles & Permissions");

        rolesGroup.MapGet("/", async (
            [FromQuery] Guid? tenantId,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetRolesQuery(tenantId, IsSuperAdmin(user)), ct);
            return Results.Ok(result);
        })
        .WithName("GetTenantRoles")
        .Produces<IReadOnlyList<RoleDto>>(StatusCodes.Status200OK);

        rolesGroup.MapGet("/{id:guid}", async (
            Guid id,
            [FromQuery] Guid? tenantId,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetRoleByIdQuery(id, tenantId, IsSuperAdmin(user)), ct);
            return Results.Ok(result);
        })
        .WithName("GetTenantRoleById")
        .Produces<RoleDto>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);

        rolesGroup.MapPost("/", async (
            [FromBody] CreateRoleRequest request,
            [FromQuery] Guid? tenantId,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            var effectiveTenantId = request.TenantId ?? tenantId;
            var result = await sender.Send(new CreateRoleCommand(
                effectiveTenantId,
                IsSuperAdmin(user),
                request.TemplateId,
                request.TemplateKey,
                request.Name,
                request.Description,
                request.Permissions), ct);
            return Results.Created($"/api/v1/admin/roles/{result.Id}", result);
        })
        .WithName("CreateTenantRole")
        .Produces<RoleDto>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status409Conflict);

        rolesGroup.MapPut("/{id:guid}", (
            Guid id,
            [FromBody] UpdateRoleRequest request,
            [FromQuery] Guid? tenantId,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) => UpdateTenantRoleAsync(id, request, tenantId, user, sender, ct))
        .WithName("ReplaceTenantRole")
        .Produces<RoleDto>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status409Conflict);

        rolesGroup.MapPatch("/{id:guid}", (
            Guid id,
            [FromBody] UpdateRoleRequest request,
            [FromQuery] Guid? tenantId,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) => UpdateTenantRoleAsync(id, request, tenantId, user, sender, ct))
        .WithName("UpdateTenantRole")
        .Produces<RoleDto>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status409Conflict);

        rolesGroup.MapDelete("/{id:guid}", async (
            Guid id,
            [FromQuery] Guid? tenantId,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            await sender.Send(new DeleteRoleCommand(id, tenantId, IsSuperAdmin(user)), ct);
            return Results.NoContent();
        })
        .WithName("DeleteTenantRole")
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status409Conflict);

        // 4. Staff Role Assignment
        var staffGroup = app.MapGroup("/api/v1/admin/staff")
            .RequireAuthorization("ManageStaff")
            .WithTags("Admin - Staff Roles");

        staffGroup.MapGet("/{userId:guid}/roles", async (
            Guid userId,
            [FromQuery] Guid? tenantId,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetStaffRolesQuery(userId, tenantId, IsSuperAdmin(user)), ct);
            return Results.Ok(result);
        })
        .WithName("GetStaffRoles")
        .Produces<StaffRolesDto>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);

        staffGroup.MapPut("/{userId:guid}/roles", async (
            Guid userId,
            [FromBody] UpdateStaffRolesRequest request,
            [FromQuery] Guid? tenantId,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            var effectiveTenantId = request.TenantId ?? tenantId;
            var result = await sender.Send(
                new UpdateStaffRolesCommand(userId, effectiveTenantId, IsSuperAdmin(user), request.Roles, request.PrimaryRole),
                ct);
            return Results.Ok(result);
        })
        .WithName("UpdateStaffRoles")
        .Produces<StaffRolesDto>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> UpdateTenantRoleAsync(
        Guid id,
        UpdateRoleRequest request,
        Guid? tenantId,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken ct)
    {
        var effectiveTenantId = request.TenantId ?? tenantId;
        var result = await sender.Send(
            new UpdateRoleCommand(id, effectiveTenantId, IsSuperAdmin(user), request.Name, request.Description, request.Permissions),
            ct);
        return Results.Ok(result);
    }

    private static bool IsSuperAdmin(ClaimsPrincipal user) =>
        user.IsInRole("super_admin") || user.IsInRole("superadmin");
}

public record CreateRoleRequest(
    Guid? TemplateId,
    string? TemplateKey,
    string? Name,
    string? Description,
    string[]? Permissions,
    Guid? TenantId
);

public record UpdateRoleRequest(
    string? Name,
    string? Description,
    string[]? Permissions,
    Guid? TenantId
);

public record CreateRoleTemplateRequest(
    string Name,
    string? Key,
    string? Description,
    string[]? Permissions
);

public record UpdateStaffRolesRequest(
    string[] Roles,
    string? PrimaryRole,
    Guid? TenantId
);
