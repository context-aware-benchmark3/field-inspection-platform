using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FieldInspectionPlatform.Data;
using FieldInspectionPlatform.Services;

namespace FieldInspectionPlatform.Endpoints;

public record RevokeRequest(string Reason);

public static class CertificateEndpoints
{
    public static void MapCertificateEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/certificates", List);
        api.MapPost("/certificates/{id:int}/revoke", Revoke);
    }

    private static async Task<IResult> List(InspectionDbContext db)
    {
        var items = await db.Certificates
            .OrderByDescending(c => c.IssuedAt)
            .Select(c => new { c.Id, c.Number, c.InspectionId, siteName = c.Site!.Name, c.IssuedAt, c.ExpiresOn, c.Revoked, c.RevokedReason, c.RevokedAt })
            .ToListAsync();
        return Results.Ok(items);
    }

    private static async Task<IResult> Revoke(int id, RevokeRequest req, ClaimsPrincipal user, InspectionDbContext db, AuditService audit, HttpContext http)
    {
        var reason = (req.Reason ?? "").Trim();
        if (reason.Length == 0)
        {
            return Results.BadRequest(new { error = "A revocation reason is required." });
        }
        if (!await db.Certificates.AnyAsync(c => c.Id == id))
        {
            return Results.NotFound();
        }
        var now = DateTime.UtcNow;
        await db.Certificates.Where(c => c.Id == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.Revoked, true).SetProperty(c => c.RevokedReason, reason).SetProperty(c => c.RevokedAt, (DateTime?)now));
        await audit.Record(user.UserId(), "certificate.revoke", $"certificate:{id}", http);
        return Results.Ok(new { id, revoked = true, reason });
    }
}
