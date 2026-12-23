using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FieldInspectionPlatform.Data;
using FieldInspectionPlatform.Services;

namespace FieldInspectionPlatform.Endpoints;

public record LoginRequest(string Email, string Password);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/auth/login", Login);
        app.MapPost("/auth/logout", (Delegate)Logout);
    }

    private static async Task<IResult> Login(LoginRequest req, HttpContext http, InspectionDbContext db, AuditService audit)
    {
        var email = (req.Email ?? "").Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email && u.Active);
        if (user is null || new PasswordHasher<StaffUser>().VerifyHashedPassword(user, user.PasswordHash, req.Password ?? "") == PasswordVerificationResult.Failed)
        {
            return Results.Json(new { error = "Email or password is incorrect." }, statusCode: StatusCodes.Status401Unauthorized);
        }
        await SignIn(http, user);
        await audit.Record(user.Id, "login", $"user:{user.Id}", http);
        return Results.Ok(new { user.Id, user.FullName, user.Role, user.Region });
    }

    public static Task SignIn(HttpContext http, StaffUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new("region", user.Region)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }

    private static async Task<IResult> Logout(HttpContext http)
    {
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.Ok(new { status = "signed-out" });
    }

    public static IResult Me(ClaimsPrincipal user)
    {
        return Results.Ok(new
        {
            id = user.UserId(),
            name = user.Identity?.Name,
            email = user.FindFirstValue(ClaimTypes.Email),
            role = user.FindFirstValue(ClaimTypes.Role),
            region = user.Region()
        });
    }
}
