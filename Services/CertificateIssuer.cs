using Microsoft.EntityFrameworkCore;
using FieldInspectionPlatform.Data;

namespace FieldInspectionPlatform.Services;

public static class CertificateIssuer
{
    public static async Task<Certificate?> IssueAsync(InspectionDbContext db, Inspection inspection)
    {
        var threshold = await SettingValue(db, "pass_threshold", 70);
        var months = await SettingValue(db, "certificate_validity_months", 12);
        if (inspection.Result == "fail" || (inspection.Score ?? 0) < threshold)
        {
            return null;
        }
        if (await db.Certificates.AnyAsync(c => c.InspectionId == inspection.Id))
        {
            return null;
        }
        var issued = DateTime.UtcNow;
        var certificate = new Certificate
        {
            InspectionId = inspection.Id,
            SiteId = inspection.SiteId,
            Number = $"FSC-{issued:yyyy}-{inspection.Id:D5}",
            IssuedAt = issued,
            ExpiresOn = issued.AddMonths(months)
        };
        db.Certificates.Add(certificate);
        return certificate;
    }

    public static async Task<int> SettingValue(InspectionDbContext db, string key, int fallback)
    {
        var setting = await db.Settings.FindAsync(key);
        return setting is not null && int.TryParse(setting.Value, out var value) ? value : fallback;
    }
}
