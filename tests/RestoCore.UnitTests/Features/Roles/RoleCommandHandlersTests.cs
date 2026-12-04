namespace RestoCore.UnitTests.Features.Roles;

using FluentAssertions;
using Moq;
using RestoCore.Application.Common.Interfaces;
using RestoCore.Application.Common.Interfaces.Repositories;
using RestoCore.Application.Features.Roles.Commands;
using RestoCore.Domain.Entities;
using Xunit;

public class RoleCommandHandlersTests
{
    private readonly Mock<IRoleRepository> _roleRepoMock = new();
    private readonly Mock<ITenantContext> _tenantContextMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    [Fact]
    public async Task CreateRole_FromTemplateWithoutCustomName_UsesTemplateNameAndPermissions()
    {
        var tenantId = Guid.NewGuid();
        var template = new Role
        {
            Id = Guid.NewGuid(),
            Key = "waiter",
            Name = "Mozo",
            Description = "Atención de salón",
            Permissions = new[] { "read_tables", "create_order" },
            IsTemplate = true
        };

        _tenantContextMock.SetupGet(c => c.TenantId).Returns(tenantId);
        _roleRepoMock
            .Setup(r => r.GetTemplateByIdOrKeyAsync(null, "waiter", It.IsAny<CancellationToken>()))
            .ReturnsAsync(template);
        _roleRepoMock
            .Setup(r => r.KeyExistsAsync(tenantId, "waiter", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new CreateRoleCommandHandler(_roleRepoMock.Object, _tenantContextMock.Object, _unitOfWorkMock.Object);
        var result = await handler.Handle(
            new CreateRoleCommand(null, false, null, "waiter", null, null, null),
            CancellationToken.None);

        result.Key.Should().Be("waiter");
        result.Name.Should().Be("Mozo");
        result.TemplateKey.Should().Be("waiter");
        result.ViewPermissions.Should().ContainSingle("read_tables");
        result.ActionPermissions.Should().ContainSingle("create_order");
        _roleRepoMock.Verify(r => r.AddRole(It.Is<Role>(x => x.TenantId == tenantId && !x.IsTemplate)), Times.Once);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateRole_FromTemplateWithCustomNameAndPermissions_CustomizesBoth()
    {
        var tenantId = Guid.NewGuid();
        var template = new Role
        {
            Id = Guid.NewGuid(),
            Key = "waiter",
            Name = "Mozo",
            Permissions = new[] { "read_tables", "create_order" },
            IsTemplate = true
        };

        _tenantContextMock.SetupGet(c => c.TenantId).Returns(tenantId);
        _roleRepoMock
            .Setup(r => r.GetTemplateByIdOrKeyAsync(template.Id, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(template);
        _roleRepoMock
            .Setup(r => r.KeyExistsAsync(tenantId, "maitre_de_salon", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new CreateRoleCommandHandler(_roleRepoMock.Object, _tenantContextMock.Object, _unitOfWorkMock.Object);
        var result = await handler.Handle(
            new CreateRoleCommand(
                null,
                false,
                template.Id,
                null,
                "Maître de Salón",
                "Encargado de salón",
                new[] { "read_tables", "read_orders", "manage_tables" }),
            CancellationToken.None);

        result.Key.Should().Be("maitre_de_salon");
        result.Name.Should().Be("Maître de Salón");
        result.ViewPermissions.Should().BeEquivalentTo(new[] { "read_tables", "read_orders" });
        result.ActionPermissions.Should().BeEquivalentTo(new[] { "manage_tables" });
    }

    [Fact]
    public async Task CreateRole_OwnerTargetingAnotherTenant_ThrowsUnauthorized()
    {
        var ownTenant = Guid.NewGuid();
        var otherTenant = Guid.NewGuid();
        _tenantContextMock.SetupGet(c => c.TenantId).Returns(ownTenant);

        var handler = new CreateRoleCommandHandler(_roleRepoMock.Object, _tenantContextMock.Object, _unitOfWorkMock.Object);
        var act = () => handler.Handle(
            new CreateRoleCommand(otherTenant, false, null, null, "Cajero", null, new[] { "read_orders" }),
            CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task CreateRole_SuperAdminTargetingAnyTenant_Succeeds()
    {
        var targetTenant = Guid.NewGuid();
        _tenantContextMock.SetupGet(c => c.TenantId).Returns((Guid?)null);
        _roleRepoMock
            .Setup(r => r.KeyExistsAsync(targetTenant, "auditor_externo", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new CreateRoleCommandHandler(_roleRepoMock.Object, _tenantContextMock.Object, _unitOfWorkMock.Object);
        var result = await handler.Handle(
            new CreateRoleCommand(targetTenant, true, null, null, "Auditor Externo", null, new[] { "read_metrics" }),
            CancellationToken.None);

        result.TenantId.Should().Be(targetTenant);
        result.ViewPermissions.Should().ContainSingle("read_metrics");
        result.ActionPermissions.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteRole_SystemRole_ThrowsInvalidOperationException()
    {
        var tenantId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        _tenantContextMock.SetupGet(c => c.TenantId).Returns(tenantId);
        _roleRepoMock
            .Setup(r => r.GetByIdAsync(roleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Role { Id = roleId, TenantId = tenantId, Key = "owner", Name = "Dueño", IsSystem = true });

        var handler = new DeleteRoleCommandHandler(_roleRepoMock.Object, _tenantContextMock.Object, _unitOfWorkMock.Object);
        var act = () => handler.Handle(new DeleteRoleCommand(roleId, null, false), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task DeleteRole_AssignedToStaff_ThrowsInvalidOperationException()
    {
        var tenantId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        _tenantContextMock.SetupGet(c => c.TenantId).Returns(tenantId);
        _roleRepoMock
            .Setup(r => r.GetByIdAsync(roleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Role { Id = roleId, TenantId = tenantId, Key = "waiter", Name = "Mozo", IsSystem = false });
        _roleRepoMock
            .Setup(r => r.CountUsersWithRoleAsync(tenantId, "waiter", It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        var handler = new DeleteRoleCommandHandler(_roleRepoMock.Object, _tenantContextMock.Object, _unitOfWorkMock.Object);
        var act = () => handler.Handle(new DeleteRoleCommand(roleId, null, false), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
