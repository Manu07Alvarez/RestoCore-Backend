namespace RestoCore.Api.Endpoints;

using RestoCore.Application.Common.Mediator;
using Microsoft.AspNetCore.Mvc;
using RestoCore.Application.Features.QrCodes.Queries;

public static class AdminTableEndpoints
{
    public static IEndpointRouteBuilder MapAdminTableEndpoints(this IEndpointRouteBuilder app)
    {
        var tablesGroup = app.MapGroup("/api/v1/admin/tables")
            .RequireAuthorization("TenantAdminOnly")
            .WithTags("Admin - Tables & QR");

        tablesGroup.MapGet("/{id:guid}/qr", (
            Guid id,
            [FromQuery] string? format,
            HttpContext httpContext,
            ISender sender) => GenerateQrFileAsync(id, format, httpContext, sender))
        .WithName("GetTableQrCode")
        .Produces(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        var qrGroup = app.MapGroup("/api/v1/admin/qr")
            .RequireAuthorization("TenantAdminOnly")
            .WithTags("Admin - Tables & QR");

        qrGroup.MapGet("/", (
            [FromQuery] Guid? tableId,
            [FromQuery] string? format,
            HttpContext httpContext,
            ISender sender) => GenerateQrFileAsync(tableId, format, httpContext, sender))
        .WithName("GetMenuQrCode")
        .Produces(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> GenerateQrFileAsync(
        Guid? tableId,
        string? format,
        HttpContext httpContext,
        ISender sender)
    {
        var requestedFormat = string.Equals(format, "png", StringComparison.OrdinalIgnoreCase) ? "png" : "svg";
        var baseUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}";

        var result = await sender.Send(new GetTableQrQuery(tableId, requestedFormat, baseUrl));
        return Results.File(result.Data, result.ContentType);
    }
}
