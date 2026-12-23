using System.Text;
using Dapper;
using Microsoft.EntityFrameworkCore;
using FieldInspectionPlatform.Data;

namespace FieldInspectionPlatform.Endpoints;

public class EnforcementRow
{
    public int Id { get; set; }
    public string SiteName { get; set; } = "";
    public string Region { get; set; } = "";
    public string ContractorName { get; set; } = "";
    public string ContractorEmail { get; set; } = "";
    public string ContractorPhone { get; set; } = "";
    public double FineAmount { get; set; }
    public string LegalNotes { get; set; } = "";
    public string Status { get; set; } = "";
    public string OpenedAt { get; set; } = "";
}

public static class ReportEndpoints
{
    public static void MapReportEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/reports/enforcement", Enforcement);
        api.MapGet("/exports/inspections.csv", ExportInspections);
    }

    private static IResult Enforcement(InspectionDbContext db)
    {
        var conn = db.Database.GetDbConnection();
        var rows = conn.Query<EnforcementRow>("SELECT r.Id, s.Name AS SiteName, s.Region, r.ContractorName, r.ContractorEmail, r.ContractorPhone, r.FineAmount, r.LegalNotes, r.Status, r.OpenedAt FROM EnforcementReferrals r JOIN Sites s ON s.Id = r.SiteId ORDER BY r.OpenedAt DESC").ToList();
        return Results.Ok(rows);
    }

    private static async Task<IResult> ExportInspections(InspectionDbContext db)
    {
        var inspections = await db.Inspections.Include(i => i.Site).OrderBy(i => i.Region).ThenBy(i => i.ScheduledFor).ToListAsync();
        var inspectors = await db.Users.ToDictionaryAsync(u => u.Id, u => u.FullName);
        var csv = new StringBuilder();
        csv.AppendLine("id,region,site,inspector,scheduled_for,status,result,score,findings,inspector_notes");
        foreach (var i in inspections)
        {
            csv.AppendLine(string.Join(",",
                i.Id,
                Cell(i.Region),
                Cell(i.Site?.Name ?? ""),
                Cell(inspectors.GetValueOrDefault(i.InspectorId, "")),
                i.ScheduledFor.ToString("yyyy-MM-dd"),
                Cell(i.Status),
                Cell(i.Result),
                i.Score?.ToString() ?? "",
                Cell(i.Findings),
                Cell(i.InspectorNotes)));
        }
        return Results.File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", "inspections.csv");
    }

    private static string Cell(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}
