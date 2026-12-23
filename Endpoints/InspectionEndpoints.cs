using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FieldInspectionPlatform.Data;
using FieldInspectionPlatform.Services;

namespace FieldInspectionPlatform.Endpoints;

public record BulkSignOffRequest(int[] InspectionIds);

public static class InspectionEndpoints
{
    public static void MapInspectionEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/inspections", List);
        api.MapGet("/inspections/{id:int}", Detail);
        api.MapPut("/inspections/{id:int}/report", SubmitReport);
        api.MapPost("/inspections/bulk-sign-off", BulkSignOff);
    }

    private static async Task<IResult> List(ClaimsPrincipal user, InspectionDbContext db)
    {
        var query = db.Inspections.AsQueryable();
        if (user.IsInRole("inspector"))
        {
            var region = user.Region();
            query = query.Where(i => i.Region == region);
        }
        var items = await query
            .OrderBy(i => i.ScheduledFor)
            .Select(i => new
            {
                i.Id,
                i.SiteId,
                siteName = i.Site!.Name,
                i.InspectorId,
                inspectorName = db.Users.Where(u => u.Id == i.InspectorId).Select(u => u.FullName).FirstOrDefault(),
                i.Region,
                i.ScheduledFor,
                i.Status,
                i.Result,
                i.Score
            })
            .ToListAsync();
        return Results.Ok(items);
    }

    private static async Task<IResult> Detail(int id, ClaimsPrincipal user, InspectionDbContext db)
    {
        var inspection = await db.Inspections.Include(i => i.Site).FirstOrDefaultAsync(i => i.Id == id);
        if (inspection is null)
        {
            return Results.NotFound();
        }
        if (user.IsInRole("inspector") && inspection.Region != user.Region())
        {
            return Results.Json(new { error = "This inspection belongs to another region." }, statusCode: StatusCodes.Status403Forbidden);
        }
        return Results.Ok(new
        {
            inspection.Id,
            inspection.SiteId,
            siteName = inspection.Site!.Name,
            inspection.InspectorId,
            inspection.Region,
            inspection.ScheduledFor,
            inspection.Status,
            inspection.Result,
            inspection.Score,
            inspection.Findings,
            inspection.InspectorNotes,
            inspection.SignedOffById,
            inspection.SignedOffAt
        });
    }

    private static async Task<IResult> SubmitReport(int id, Inspection input, ClaimsPrincipal user, InspectionDbContext db, AuditService audit, HttpContext http)
    {
        var inspection = await db.Inspections.FindAsync(id);
        if (inspection is null)
        {
            return Results.NotFound();
        }
        if (inspection.InspectorId != user.UserId())
        {
            return Results.Json(new { error = "This inspection is assigned to another inspector." }, statusCode: StatusCodes.Status403Forbidden);
        }
        if (inspection.Status == "signed_off")
        {
            return Results.Conflict(new { error = "Signed-off inspections can no longer be edited." });
        }
        input.Id = inspection.Id;
        db.Entry(inspection).CurrentValues.SetValues(input);
        await db.SaveChangesAsync();
        await audit.Record(user.UserId(), "inspection.report", $"inspection:{inspection.Id}", http);
        return Results.Ok(new { inspection.Id, inspection.Status, inspection.Result, inspection.Score });
    }

    private static async Task<IResult> BulkSignOff(BulkSignOffRequest req, ClaimsPrincipal user, InspectionDbContext db, AuditService audit, HttpContext http)
    {
        if (req.InspectionIds is null || req.InspectionIds.Length == 0)
        {
            return Results.BadRequest(new { error = "Select at least one inspection." });
        }
        var ids = req.InspectionIds;
        var me = user.UserId();
        var now = DateTime.UtcNow;
        var updated = await db.Inspections.Where(i => ids.Contains(i.Id) && i.Status == "submitted").ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, "signed_off").SetProperty(i => i.SignedOffById, (int?)me).SetProperty(i => i.SignedOffAt, (DateTime?)now));
        var signed = await db.Inspections.Where(i => ids.Contains(i.Id) && i.Status == "signed_off" && i.SignedOffById == me).ToListAsync();
        var issued = new List<string>();
        foreach (var inspection in signed)
        {
            var certificate = await CertificateIssuer.IssueAsync(db, inspection);
            if (certificate is not null)
            {
                issued.Add(certificate.Number);
            }
        }
        await db.SaveChangesAsync();
        await audit.Record(me, "inspection.bulk_sign_off", string.Join(",", ids.Select(i => $"inspection:{i}")), http);
        return Results.Ok(new { signedOff = updated, certificates = issued });
    }
}
