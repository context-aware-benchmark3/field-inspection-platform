using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FieldInspectionPlatform.Data;
using FieldInspectionPlatform.Services;

namespace FieldInspectionPlatform.Endpoints;

public static class DashboardEndpoints
{
    public static void MapDashboardEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/dashboard", Summary);
    }

    private static async Task<IResult> Summary(ClaimsPrincipal user, InspectionDbContext db)
    {
        var me = user.UserId();
        var query = db.Inspections.AsQueryable();
        if (user.IsInRole("inspector"))
        {
            var region = user.Region();
            query = query.Where(i => i.Region == region);
        }
        var scheduled = await query.CountAsync(i => i.Status == "scheduled");
        var submitted = await query.CountAsync(i => i.Status == "submitted");
        var signedOff = await query.CountAsync(i => i.Status == "signed_off");
        var mine = await db.Inspections.CountAsync(i => i.InspectorId == me && i.Status == "scheduled");
        var activeCertificates = await db.Certificates.CountAsync(c => !c.Revoked);
        return Results.Ok(new { scheduled, submitted, signedOff, assignedToMe = mine, activeCertificates });
    }
}
