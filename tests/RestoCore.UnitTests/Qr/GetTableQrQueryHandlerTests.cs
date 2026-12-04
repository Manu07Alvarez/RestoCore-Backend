namespace RestoCore.UnitTests.Qr;

using FluentAssertions;
using Moq;
using RestoCore.Application.Common.Interfaces;
using RestoCore.Application.Common.Interfaces.Repositories;
using RestoCore.Application.Features.QrCodes.Queries;
using RestoCore.Domain.Entities;
using Xunit;

public class GetTableQrQueryHandlerTests
{
    private readonly Mock<ITenantRepository> _tenantRepoMock = new();
    private readonly Mock<ITenantContext> _tenantContextMock = new();
    private readonly Mock<IQrCodeService> _qrServiceMock = new();
    private readonly GetTableQrQueryHandler _handler;

    public GetTableQrQueryHandlerTests()
    {
        _qrServiceMock
            .Setup(s => s.GenerateSvg(It.IsAny<string>()))
            .Returns("<svg></svg>");
        _qrServiceMock
            .Setup(s => s.GeneratePng(It.IsAny<string>(), It.IsAny<int>()))
            .Returns(new byte[] { 0x89, 0x50, 0x4E, 0x47 });

        _handler = new GetTableQrQueryHandler(
            _tenantRepoMock.Object,
            _tenantContextMock.Object,
            _qrServiceMock.Object);
    }

    [Theory]
    [InlineData("Basic")]
    [InlineData("Standard")]
    public async Task Handle_BasicOrStandardPlan_WithoutTableId_GeneratesMenuOnlyQr(string planTier)
    {
        var tenantId = Guid.NewGuid();
        _tenantContextMock.SetupGet(c => c.TenantId).Returns(tenantId);
        _tenantRepoMock
            .Setup(r => r.GetTenantByIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Tenant { Id = tenantId, Slug = "el-gato-negro", PlanTier = planTier });

        var result = await _handler.Handle(
            new GetTableQrQuery(null, "svg", "https://app.restocore.com/"),
            CancellationToken.None);

        result.ContentType.Should().Be("image/svg+xml");
        _qrServiceMock.Verify(
            s => s.GenerateSvg("https://app.restocore.com/r/el-gato-negro"),
            Times.Once);
        _tenantRepoMock.Verify(
            r => r.GetTableWithTenantByIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("Basic")]
    [InlineData("Standard")]
    public async Task Handle_BasicOrStandardPlan_WithTableId_ThrowsUnauthorizedAccessException(string planTier)
    {
        var tenantId = Guid.NewGuid();
        var tableId = Guid.NewGuid();
        _tenantContextMock.SetupGet(c => c.TenantId).Returns(tenantId);
        _tenantRepoMock
            .Setup(r => r.GetTenantByIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Tenant { Id = tenantId, Slug = "el-gato-negro", PlanTier = planTier });

        var act = () => _handler.Handle(
            new GetTableQrQuery(tableId, "svg", "https://app.restocore.com"),
            CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _tenantRepoMock.Verify(
            r => r.GetTableWithTenantByIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_ProPlan_WithTableId_GeneratesTableLinkedQr()
    {
        var tenantId = Guid.NewGuid();
        var tableId = Guid.NewGuid();
        var tenant = new Tenant { Id = tenantId, Slug = "el-gato-negro", PlanTier = "Pro" };
        var table = new Table { Id = tableId, TenantId = tenantId, Token = "tok-123", Tenant = tenant };

        _tenantContextMock.SetupGet(c => c.TenantId).Returns(tenantId);
        _tenantRepoMock
            .Setup(r => r.GetTenantByIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tenant);
        _tenantRepoMock
            .Setup(r => r.GetTableWithTenantByIdAsync(tableId, tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(table);

        var result = await _handler.Handle(
            new GetTableQrQuery(tableId, "png", "https://app.restocore.com"),
            CancellationToken.None);

        result.ContentType.Should().Be("image/png");
        _qrServiceMock.Verify(
            s => s.GeneratePng("https://app.restocore.com/r/el-gato-negro?table_token=tok-123", It.IsAny<int>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_ProPlan_WithoutTableId_GeneratesMenuOnlyQr()
    {
        var tenantId = Guid.NewGuid();
        _tenantContextMock.SetupGet(c => c.TenantId).Returns(tenantId);
        _tenantRepoMock
            .Setup(r => r.GetTenantByIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Tenant { Id = tenantId, Slug = "el-gato-negro", PlanTier = "Pro" });

        var result = await _handler.Handle(
            new GetTableQrQuery(null, "svg", "https://app.restocore.com"),
            CancellationToken.None);

        result.ContentType.Should().Be("image/svg+xml");
        _qrServiceMock.Verify(
            s => s.GenerateSvg("https://app.restocore.com/r/el-gato-negro"),
            Times.Once);
    }
}
