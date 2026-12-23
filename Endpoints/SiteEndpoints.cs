using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FieldInspectionPlatform.Data;
using FieldInspectionPlatform.Services;

namespace FieldInspectionPlatform.Endpoints;

public static class SiteEndpoints
{
    public static void MapSiteEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/sites", List);
        api.MapPut("/sites/{id:int}", Update);
    }

    private static async Task<IResult> List(ClaimsPrincipal user, InspectionDbContext db)
    {
        var query = db.Sites.AsQueryable();
        if (user.IsInRole("inspector"))
        {
            var region = user.Region();
            query = query.Where(s => s.Region == region);
        }
        var sites = await query.OrderBy(s => s.Name).ToListAsync();
        return Results.Ok(sites);
    }

    private static async Task<IResult> Update(int id, Site input, ClaimsPrincipal user, InspectionDbContext db, AuditService audit, HttpContext http)
    {
        var site = await db.Sites.FindAsync(id);
        if (site is null)
        {
            return Results.NotFound();
        }
        if (user.IsInRole("inspector") && site.Region != user.Region())
        {
            return Results.Json(new { error = "This site belongs to another region." }, statusCode: StatusCodes.Status403Forbidden);
        }
        input.Id = site.Id;
        db.Entry(site).CurrentValues.SetValues(input);
        await db.SaveChangesAsync();
        await audit.Record(user.UserId(), "site.update", $"site:{site.Id}", http);
        return Results.Ok(site);
    }
}
