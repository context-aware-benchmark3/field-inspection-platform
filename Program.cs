using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using FieldInspectionPlatform.Data;
using FieldInspectionPlatform.Endpoints;
using FieldInspectionPlatform.Services;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.WebHost.UseUrls(config["Hosting:Url"]!);

Directory.CreateDirectory("App_Data");

builder.Services.AddDbContext<InspectionDbContext>(o => o.UseSqlite(config.GetConnectionString("Inspections")));
builder.Services.AddScoped<AuditService>();
builder.Services.AddControllers();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = "fsi_session";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("AdminOnly", p => p.RequireRole("admin"));
    o.AddPolicy("LeadOrAdmin", p => p.RequireRole("lead", "admin"));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
    db.Database.EnsureDeleted();
    db.Database.EnsureCreated();
    Seeder.Run(db);
}

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/login.html"));
app.MapAuthEndpoints();

var api = app.MapGroup("/api").RequireAuthorization();
api.MapGet("/me", AuthEndpoints.Me);
api.MapDashboardEndpoints();
api.MapInspectionEndpoints();
api.MapSiteEndpoints();
api.MapCertificateEndpoints();
api.MapStaffEndpoints();
api.MapReportEndpoints();
api.MapProfileEndpoints();

var admin = app.MapGroup("/api/admin").RequireAuthorization("AdminOnly");
admin.MapAdminEndpoints();

app.MapControllers();

app.Run();
