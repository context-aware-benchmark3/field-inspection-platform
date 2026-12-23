using Microsoft.EntityFrameworkCore;
using FieldInspectionPlatform.Data;

namespace FieldInspectionPlatform.Endpoints;

public static class StaffEndpoints
{
    public static void MapStaffEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/staff", List);
    }

    private static async Task<IResult> List(InspectionDbContext db)
    {
        var staff = await db.Users.OrderBy(u => u.FullName).ToListAsync();
        return Results.Ok(staff);
    }
}
