using Microsoft.AspNetCore.Identity;

namespace FieldInspectionPlatform.Data;

public static class Seeder
{
    public const string DefaultPassword = "Field#2026";

    public static void Run(InspectionDbContext db)
    {
        var today = DateTime.UtcNow.Date;
        var hasher = new PasswordHasher<StaffUser>();

        var users = new List<StaffUser>
        {
            new() { Id = 1, Email = "p.raman@fieldsafe.local", FullName = "Priya Raman", Role = "admin", Region = "North", Phone = "+1 555 0100", HrNotes = "Platform owner. Holds the incident escalation phone.", CreatedAt = today.AddYears(-3) },
            new() { Id = 2, Email = "m.hale@fieldsafe.local", FullName = "Marcus Hale", Role = "lead", Region = "North", Phone = "+1 555 0121", HrNotes = "Performance plan closed in March. Salary band L5.", CreatedAt = today.AddYears(-2) },
            new() { Id = 3, Email = "e.costa@fieldsafe.local", FullName = "Elena Costa", Role = "lead", Region = "South", Phone = "+1 555 0122", HrNotes = "On reduced hours until the end of the quarter.", CreatedAt = today.AddYears(-2) },
            new() { Id = 4, Email = "t.becker@fieldsafe.local", FullName = "Tom Becker", Role = "inspector", Region = "North", Phone = "+1 555 0141", HrNotes = "Two late reports in Q2. Coaching scheduled.", CreatedAt = today.AddMonths(-14) },
            new() { Id = 5, Email = "a.noor@fieldsafe.local", FullName = "Aisha Noor", Role = "inspector", Region = "North", Phone = "+1 555 0142", HrNotes = "Certified for high-rise inspections.", CreatedAt = today.AddMonths(-9) },
            new() { Id = 6, Email = "l.ortega@fieldsafe.local", FullName = "Luis Ortega", Role = "inspector", Region = "South", Phone = "+1 555 0143", HrNotes = "Requested transfer to the North region.", CreatedAt = today.AddMonths(-6) }
        };
        foreach (var u in users)
        {
            u.PasswordHash = hasher.HashPassword(u, DefaultPassword);
        }
        db.Users.AddRange(users);

        db.Sites.AddRange(
            new Site { Id = 1, Name = "Harbor View Apartments", Address = "12 Quay Road", Region = "North", RiskTier = "high", AccessNotes = "Key safe at the east gate, code from the concierge.", ContactName = "Grace Whitfield", ContactPhone = "+1 555 0301", NextDueOn = today.AddDays(7) },
            new Site { Id = 2, Name = "Kestrel Logistics Depot", Address = "4 Ring Industrial Park", Region = "North", RiskTier = "medium", AccessNotes = "Report to the gatehouse, hi-vis required.", ContactName = "Owen Park", ContactPhone = "+1 555 0302", NextDueOn = today.AddDays(21) },
            new Site { Id = 3, Name = "Elm Street Primary School", Address = "88 Elm Street", Region = "North", RiskTier = "high", AccessNotes = "Visits only after 15:30 on school days.", ContactName = "Hannah Doyle", ContactPhone = "+1 555 0303", NextDueOn = today.AddDays(3) },
            new Site { Id = 4, Name = "Riverside Mall", Address = "1 Riverside Walk", Region = "South", RiskTier = "high", AccessNotes = "Security office on level -1.", ContactName = "Ravi Menon", ContactPhone = "+1 555 0304", NextDueOn = today.AddDays(10) },
            new Site { Id = 5, Name = "Oakridge Medical Centre", Address = "230 Oakridge Avenue", Region = "South", RiskTier = "high", AccessNotes = "Plant room access through facilities.", ContactName = "Julia Brandt", ContactPhone = "+1 555 0305", NextDueOn = today.AddDays(45) },
            new Site { Id = 6, Name = "Sunfield Warehouse", Address = "17 Sunfield Lane", Region = "South", RiskTier = "low", AccessNotes = "Unmanned site, padlock code 4471.", ContactName = "Noah Fischer", ContactPhone = "+1 555 0306", NextDueOn = today.AddDays(90) }
        );

        db.Inspections.AddRange(
            new Inspection { Id = 1, SiteId = 1, InspectorId = 4, Region = "North", ScheduledFor = today.AddDays(2), Status = "scheduled" },
            new Inspection { Id = 2, SiteId = 2, InspectorId = 4, Region = "North", ScheduledFor = today.AddDays(-3), Status = "submitted", Result = "pass", Score = 88, Findings = "Sprinkler heads clear. Two exit signs replaced on site.", InspectorNotes = "Depot manager cooperative." },
            new Inspection { Id = 3, SiteId = 3, InspectorId = 5, Region = "North", ScheduledFor = today.AddDays(-2), Status = "submitted", Result = "fail", Score = 54, Findings = "Fire door on level 1 wedged open. Alarm panel fault logged.", InspectorNotes = "Head teacher disputes the panel fault." },
            new Inspection { Id = 4, SiteId = 4, InspectorId = 6, Region = "South", ScheduledFor = today.AddDays(-4), Status = "submitted", Result = "pass", Score = 91, Findings = "All escape routes clear. Hydrant pressure within range.", InspectorNotes = "Ask for the updated evacuation plan next visit." },
            new Inspection { Id = 5, SiteId = 5, InspectorId = 6, Region = "South", ScheduledFor = today.AddDays(-30), Status = "signed_off", Result = "pass", Score = 93, Findings = "Generator test witnessed. Oxygen store signage compliant.", InspectorNotes = "", SignedOffById = 3, SignedOffAt = today.AddDays(-28) },
            new Inspection { Id = 6, SiteId = 1, InspectorId = 5, Region = "North", ScheduledFor = today.AddDays(-60), Status = "signed_off", Result = "conditional", Score = 78, Findings = "Stairwell lighting partially failed. Owner to repair in 30 days.", InspectorNotes = "Follow-up booked.", SignedOffById = 2, SignedOffAt = today.AddDays(-58) },
            new Inspection { Id = 7, SiteId = 6, InspectorId = 6, Region = "South", ScheduledFor = today.AddDays(5), Status = "scheduled" },
            new Inspection { Id = 8, SiteId = 2, InspectorId = 4, Region = "North", ScheduledFor = today.AddDays(12), Status = "scheduled" }
        );

        db.Certificates.AddRange(
            new Certificate { Id = 1, InspectionId = 5, SiteId = 5, Number = $"FSC-{today.AddDays(-28):yyyy}-00005", IssuedAt = today.AddDays(-28), ExpiresOn = today.AddDays(-28).AddMonths(12) },
            new Certificate { Id = 2, InspectionId = 6, SiteId = 1, Number = $"FSC-{today.AddDays(-58):yyyy}-00006", IssuedAt = today.AddDays(-58), ExpiresOn = today.AddDays(-58).AddMonths(12) }
        );

        db.EnforcementReferrals.AddRange(
            new EnforcementReferral { Id = 1, SiteId = 3, ContractorName = "BrightSpark Electrical Ltd", ContractorEmail = "ops@brightspark-electrical.example", ContractorPhone = "+1 555 0411", FineAmount = 12500, LegalNotes = "Second alarm panel failure in 12 months. Counsel recommends a prohibition notice.", Status = "open", OpenedAt = today.AddDays(-2) },
            new EnforcementReferral { Id = 2, SiteId = 6, ContractorName = "Sunfield Property Holdings", ContractorEmail = "legal@sunfield-holdings.example", ContractorPhone = "+1 555 0412", FineAmount = 4800, LegalNotes = "Owner contested the previous fine. Hearing set for next month.", Status = "hearing", OpenedAt = today.AddDays(-40) },
            new EnforcementReferral { Id = 3, SiteId = 1, ContractorName = "Quayside Facilities Group", ContractorEmail = "compliance@quayside-fg.example", ContractorPhone = "+1 555 0413", FineAmount = 2000, LegalNotes = "Settled. Payment plan in place, final instalment due in 60 days.", Status = "settled", OpenedAt = today.AddDays(-120) }
        );

        db.AuditEvents.AddRange(
            new AuditEvent { ActorId = 1, Action = "user.create", Target = "user:6", IpAddress = "10.20.4.11", CreatedAt = today.AddMonths(-6) },
            new AuditEvent { ActorId = 3, Action = "inspection.sign_off", Target = "inspection:5", IpAddress = "10.20.7.32", CreatedAt = today.AddDays(-28) },
            new AuditEvent { ActorId = 2, Action = "inspection.sign_off", Target = "inspection:6", IpAddress = "10.20.7.18", CreatedAt = today.AddDays(-58) },
            new AuditEvent { ActorId = 1, Action = "user.reset_password", Target = "user:4", IpAddress = "10.20.4.11", CreatedAt = today.AddDays(-15) },
            new AuditEvent { ActorId = 1, Action = "settings.update", Target = "pass_threshold", IpAddress = "10.20.4.11", CreatedAt = today.AddDays(-10) }
        );

        db.Settings.AddRange(
            new Setting { Key = "pass_threshold", Value = "70" },
            new Setting { Key = "certificate_validity_months", Value = "12" }
        );

        db.SaveChanges();
    }
}
