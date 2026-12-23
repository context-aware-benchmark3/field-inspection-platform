using System.Security.Claims;

namespace FieldInspectionPlatform.Services;

public static class UserClaims
{
    public static int UserId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static string Region(this ClaimsPrincipal user) => user.FindFirstValue("region") ?? "";
}
