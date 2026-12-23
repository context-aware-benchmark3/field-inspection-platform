using System.ComponentModel.DataAnnotations;

namespace FieldInspectionPlatform.Data;

public class StaffUser
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Role { get; set; } = "inspector";
    public string Region { get; set; } = "";
    public string Phone { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string HrNotes { get; set; } = "";
    public bool Active { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public class Site
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string Region { get; set; } = "";
    public string RiskTier { get; set; } = "medium";
    public string AccessNotes { get; set; } = "";
    public string ContactName { get; set; } = "";
    public string ContactPhone { get; set; } = "";
    public DateTime NextDueOn { get; set; }
}

public class Inspection
{
    public int Id { get; set; }
    public int SiteId { get; set; }
    public Site? Site { get; set; }
    public int InspectorId { get; set; }
    public string Region { get; set; } = "";
    public DateTime ScheduledFor { get; set; }
    public string Status { get; set; } = "scheduled";
    public string Result { get; set; } = "";
    public int? Score { get; set; }
    public string Findings { get; set; } = "";
    public string InspectorNotes { get; set; } = "";
    public int? SignedOffById { get; set; }
    public DateTime? SignedOffAt { get; set; }
}

public class Certificate
{
    public int Id { get; set; }
    public int InspectionId { get; set; }
    public int SiteId { get; set; }
    public Site? Site { get; set; }
    public string Number { get; set; } = "";
    public DateTime IssuedAt { get; set; }
    public DateTime ExpiresOn { get; set; }
    public bool Revoked { get; set; }
    public string RevokedReason { get; set; } = "";
    public DateTime? RevokedAt { get; set; }
}

public class EnforcementReferral
{
    public int Id { get; set; }
    public int SiteId { get; set; }
    public string ContractorName { get; set; } = "";
    public string ContractorEmail { get; set; } = "";
    public string ContractorPhone { get; set; } = "";
    public double FineAmount { get; set; }
    public string LegalNotes { get; set; } = "";
    public string Status { get; set; } = "open";
    public DateTime OpenedAt { get; set; }
}

public class AuditEvent
{
    public int Id { get; set; }
    public int? ActorId { get; set; }
    public string Action { get; set; } = "";
    public string Target { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class Setting
{
    [Key]
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}
