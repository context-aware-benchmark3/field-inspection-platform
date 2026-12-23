using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FieldInspectionPlatform.Data;
using FieldInspectionPlatform.Services;

namespace FieldInspectionPlatform.Controllers;

[ApiController]
[Route("api/inspections")]
[Authorize(Roles = "lead,admin")]
public class ReviewController(InspectionDbContext db, AuditService audit) : ControllerBase
{
    [HttpPost("{id:int}/sign-off")]
    public async Task<IActionResult> SignOff(int id)
    {
        var inspection = await db.Inspections.FindAsync(id);
        if (inspection is null)
        {
            return NotFound();
        }
        if (inspection.Status != "submitted")
        {
            return Conflict(new { error = "Only submitted inspections can be signed off." });
        }
        inspection.Status = "signed_off";
        inspection.SignedOffById = User.UserId();
        inspection.SignedOffAt = DateTime.UtcNow;
        var certificate = await CertificateIssuer.IssueAsync(db, inspection);
        await db.SaveChangesAsync();
        await audit.Record(User.UserId(), "inspection.sign_off", $"inspection:{inspection.Id}", HttpContext);
        return Ok(new { inspection.Id, inspection.Status, certificate = certificate?.Number });
    }
}
