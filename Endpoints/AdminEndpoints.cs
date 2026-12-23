using System.Security.Claims;
using FieldInspectionPlatform.Data;
using FieldInspectionPlatform.Services;

namespace FieldInspectionPlatform.Endpoints;

public record SettingsRequest(int PassThreshold, int CertificateValidityMonths);

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/settings", Get);
        admin.MapPut("/settings", Update);
    }

    private static async Task<IResult> Get(InspectionDbContext db)
    {
        return Results.Ok(new
        {
            passThreshold = await CertificateIssuer.SettingValue(db, "pass_threshold", 70),
            certificateValidityMonths = await CertificateIssuer.SettingValue(db, "certificate_validity_months", 12)
        });
    }

    private static async Task<IResult> Update(SettingsRequest req, ClaimsPrincipal user, InspectionDbContext db, AuditService audit, HttpContext http)
    {
        if (req.PassThreshold is < 0 or > 100 || req.CertificateValidityMonths is < 1 or > 60)
        {
            return Results.BadRequest(new { error = "Pass threshold must be 0-100 and validity 1-60 months." });
        }
        var threshold = await db.Settings.FindAsync("pass_threshold");
        var validity = await db.Settings.FindAsync("certificate_validity_months");
        threshold!.Value = req.PassThreshold.ToString();
        validity!.Value = req.CertificateValidityMonths.ToString();
        await db.SaveChangesAsync();
        await audit.Record(user.UserId(), "settings.update", "pass_threshold,certificate_validity_months", http);
        return Results.Ok(new { passThreshold = req.PassThreshold, certificateValidityMonths = req.CertificateValidityMonths });
    }
}
