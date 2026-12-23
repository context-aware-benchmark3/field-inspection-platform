using FieldInspectionPlatform.Data;

namespace FieldInspectionPlatform.Services;

public class AuditService(InspectionDbContext db)
{
    public async Task Record(int? actorId, string action, string target, HttpContext http)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            ActorId = actorId,
            Action = action,
            Target = target,
            IpAddress = http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }
}
