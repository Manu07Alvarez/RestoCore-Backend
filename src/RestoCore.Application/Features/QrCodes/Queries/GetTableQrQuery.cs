namespace RestoCore.Application.Features.QrCodes.Queries;

using RestoCore.Application.Common.Mediator;
using RestoCore.Application.Common.Interfaces;
using RestoCore.Application.Common.Interfaces.Repositories;

public record GetTableQrQuery(
    Guid? TableId,
    string Format, // "svg" or "png"
    string BaseUrl
) : IRequest<QrResult>;

public record QrResult(
    string ContentType,
    byte[] Data
);

public class GetTableQrQueryHandler : IRequestHandler<GetTableQrQuery, QrResult>
{
    private readonly ITenantRepository _tenantRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IQrCodeService _qrCodeService;

    public GetTableQrQueryHandler(
        ITenantRepository tenantRepository,
        ITenantContext tenantContext,
        IQrCodeService qrCodeService)
    {
        _tenantRepository = tenantRepository;
        _tenantContext = tenantContext;
        _qrCodeService = qrCodeService;
    }

    public async Task<QrResult> Handle(GetTableQrQuery request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant context is required.");
        var tenant = await _tenantRepository.GetTenantByIdAsync(tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Tenant {tenantId} was not found.");

        var isBasicPlan = string.Equals(tenant.PlanTier, "Basic", StringComparison.OrdinalIgnoreCase)
            || string.Equals(tenant.PlanTier, "Standard", StringComparison.OrdinalIgnoreCase);

        if (isBasicPlan && request.TableId.HasValue)
        {
            throw new UnauthorizedAccessException("Table-linked QR codes are not available for Basic or Standard plans.");
        }

        var tenantSlug = string.IsNullOrWhiteSpace(tenant.Slug) ? "menu" : tenant.Slug;
        var baseUrl = request.BaseUrl.TrimEnd('/');
        string targetUrl;

        if (request.TableId.HasValue)
        {
            var table = await _tenantRepository.GetTableWithTenantByIdAsync(request.TableId.Value, tenantId, cancellationToken)
                ?? throw new KeyNotFoundException($"Table {request.TableId.Value} was not found for current tenant.");

            targetUrl = $"{baseUrl}/r/{tenantSlug}?table_token={table.Token}";
        }
        else
        {
            targetUrl = $"{baseUrl}/r/{tenantSlug}";
        }

        if (string.Equals(request.Format, "png", StringComparison.OrdinalIgnoreCase))
        {
            var pngBytes = _qrCodeService.GeneratePng(targetUrl);
            return new QrResult("image/png", pngBytes);
        }

        var svgString = _qrCodeService.GenerateSvg(targetUrl);
        var svgBytes = System.Text.Encoding.UTF8.GetBytes(svgString);
        return new QrResult("image/svg+xml", svgBytes);
    }
}
