using System.Security.Claims;
using FieldInspectionPlatform.Data;
using FieldInspectionPlatform.Services;

namespace FieldInspectionPlatform.Endpoints;

public static class ProfileEndpoints
{
    public static void MapProfileEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/profile", Get);
        api.MapPut("/profile", Update);
    }

    private static async Task<IResult> Get(ClaimsPrincipal user, InspectionDbContext db)
    {
        var me = await db.Users.FindAsync(user.UserId());
        if (me is null)
        {
            return Results.NotFound();
        }
        return Results.Ok(new { me.Id, me.Email, me.FullName, me.Role, me.Region, me.Phone });
    }

    private static async Task<IResult> Update(StaffUser input, ClaimsPrincipal user, InspectionDbContext db, AuditService audit, HttpContext http)
    {
        var me = await db.Users.FindAsync(user.UserId());
        if (me is null)
        {
            return Results.NotFound();
        }
        if (string.IsNullOrWhiteSpace(input.FullName))
        {
            return Results.BadRequest(new { error = "Full name is required." });
        }
        input.Id = me.Id;
        input.Email = me.Email;
        input.PasswordHash = me.PasswordHash;
        input.HrNotes = me.HrNotes;
        input.Active = me.Active;
        input.CreatedAt = me.CreatedAt;
        db.Entry(me).CurrentValues.SetValues(input);
        await db.SaveChangesAsync();
        await AuthEndpoints.SignIn(http, me);
        await audit.Record(me.Id, "profile.update", $"user:{me.Id}", http);
        return Results.Ok(new { me.Id, me.Email, me.FullName, me.Role, me.Region, me.Phone });
    }
}
