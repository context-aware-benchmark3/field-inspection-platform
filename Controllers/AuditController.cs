using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FieldInspectionPlatform.Data;

namespace FieldInspectionPlatform.Controllers;

[ApiController]
[Route("api/audit")]
[Authorize]
public class AuditController(InspectionDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List()
    {
        var events = await db.AuditEvents.OrderByDescending(e => e.CreatedAt).Take(200).Select(e => new { e.Id, actor = db.Users.Where(u => u.Id == e.ActorId).Select(u => u.FullName).FirstOrDefault(), actorEmail = db.Users.Where(u => u.Id == e.ActorId).Select(u => u.Email).FirstOrDefault(), e.Action, e.Target, e.IpAddress, e.CreatedAt }).ToListAsync();
        return Ok(events);
    }
}
