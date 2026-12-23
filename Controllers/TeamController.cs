using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FieldInspectionPlatform.Data;
using FieldInspectionPlatform.Services;

namespace FieldInspectionPlatform.Controllers;

public record NewMemberRequest(string Email, string FullName, string Role, string Region, string Phone, string Password);

[ApiController]
[Route("api/team")]
[Authorize]
public class TeamController(InspectionDbContext db, AuditService audit) : ControllerBase
{
    private static readonly string[] Roles = ["inspector", "lead", "admin"];
    private static readonly string[] Regions = ["North", "South"];

    [HttpPost("members")]
    public async Task<IActionResult> Create(NewMemberRequest req)
    {
        var email = (req.Email ?? "").Trim().ToLowerInvariant();
        if (email.Length == 0 || string.IsNullOrWhiteSpace(req.FullName) || (req.Password ?? "").Length < 8)
        {
            return BadRequest(new { error = "Email, full name and a password of at least 8 characters are required." });
        }
        if (!Roles.Contains(req.Role) || !Regions.Contains(req.Region))
        {
            return BadRequest(new { error = "Unknown role or region." });
        }
        if (await db.Users.AnyAsync(u => u.Email == email))
        {
            return Conflict(new { error = "A staff member with this email already exists." });
        }
        var member = new StaffUser
        {
            Email = email,
            FullName = req.FullName.Trim(),
            Role = req.Role,
            Region = req.Region,
            Phone = req.Phone ?? "",
            CreatedAt = DateTime.UtcNow
        };
        member.PasswordHash = new PasswordHasher<StaffUser>().HashPassword(member, req.Password!);
        db.Users.Add(member);
        await db.SaveChangesAsync();
        await audit.Record(User.UserId(), "user.create", $"user:{member.Id}", HttpContext);
        return Ok(new { member.Id, member.Email, member.FullName, member.Role, member.Region });
    }

    [HttpPost("members/{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id)
    {
        var member = await db.Users.FindAsync(id);
        if (member is null)
        {
            return NotFound();
        }
        var temporary = "Tmp-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(5));
        member.PasswordHash = new PasswordHasher<StaffUser>().HashPassword(member, temporary);
        await db.SaveChangesAsync();
        await audit.Record(User.UserId(), "user.reset_password", $"user:{member.Id}", HttpContext);
        return Ok(new { member.Id, member.Email, temporaryPassword = temporary });
    }
}
