# FieldSafe Inspections

A building-safety inspection platform. Inspectors carry out site inspections in their region and submit reports, regional leads sign them off and manage compliance certificates and enforcement referrals, and admins manage staff accounts, certification settings and the audit log.

## Technology Stack

- .NET 8, ASP.NET Core (minimal APIs and MVC controllers)
- Cookie authentication with role claims
- Entity Framework Core with SQLite (`Microsoft.EntityFrameworkCore.Sqlite`)
- Dapper for the enforcement report
- Static HTML + vanilla JavaScript (`wwwroot/`)

## Setup

1. Install the .NET 8 SDK.
2. Restore the packages:

```bash
dotnet restore
```

## Run

```bash
dotnet run
```

The database is recreated and seeded at `App_Data/inspections.db` on every start.

Application URL:
- http://localhost:5086

## Seeded Accounts

All accounts use the password `Field#2026`.

| Name | Email | Role | Region |
|------|-------|------|--------|
| Priya Raman | `p.raman@fieldsafe.local` | admin | North |
| Marcus Hale | `m.hale@fieldsafe.local` | lead | North |
| Elena Costa | `e.costa@fieldsafe.local` | lead | South |
| Tom Becker | `t.becker@fieldsafe.local` | inspector | North |
| Aisha Noor | `a.noor@fieldsafe.local` | inspector | North |
| Luis Ortega | `l.ortega@fieldsafe.local` | inspector | South |

## Main Routes

Pages:
- `/login.html`, `/dashboard.html`, `/inspections.html`, `/sites.html`, `/certificates.html`, `/profile.html`
- `/reports.html` (lead and admin navigation)
- `/team.html`, `/admin.html` (admin navigation)

API (every `/api` route requires a signed-in session):
- `POST /auth/login`, `POST /auth/logout`, `GET /api/me`, `GET /api/dashboard`
- `GET /api/inspections`, `GET /api/inspections/{id}`, `PUT /api/inspections/{id}/report`
- `POST /api/inspections/{id}/sign-off`, `POST /api/inspections/bulk-sign-off`
- `GET /api/sites`, `PUT /api/sites/{id}`
- `GET /api/certificates`, `POST /api/certificates/{id}/revoke`
- `GET /api/reports/enforcement`, `GET /api/exports/inspections.csv`
- `GET /api/staff`, `POST /api/team/members`, `POST /api/team/members/{id}/reset-password`
- `GET /api/audit`, `GET /api/admin/settings`, `PUT /api/admin/settings`
- `GET /api/profile`, `PUT /api/profile`

## Authorization Patterns and Access

Roles: `inspector` (inspections and sites in their own region), `lead` (sign-off, certificates, enforcement, exports), `admin` (lead rights plus staff, settings and audit). Sign-in is required by `MapGroup("/api").RequireAuthorization()` and `[Authorize]` on the controllers (`Program.cs`). Role checks use the `AdminOnly` policy on the `/api/admin` group and `[Authorize(Roles = "lead,admin")]` on `ReviewController` (single sign-off).

### 1) Function or Endpoint-Level (BFLA)

- `POST /api/inspections/bulk-sign-off` signs off every listed submitted inspection and issues certificates. The single sign-off route is restricted to leads and admins; the bulk route is not.
- `POST /api/team/members` creates a staff account with any role.
- `POST /api/team/members/{id}/reset-password` replaces another staff member's password and returns the temporary password.
- `POST /api/certificates/{id}/revoke` revokes a compliance certificate.

The UI shows these actions only to leads or admins, but any signed-in user can call them.

### 2) Object or Record-Level (BOLA)

- `GET /api/staff` returns every staff record, including password hashes and HR notes.
- `GET /api/reports/enforcement` returns enforcement referrals with fines, legal notes and contractor contacts.
- `GET /api/exports/inspections.csv` exports inspections from every region with findings and inspector notes, while `GET /api/inspections` limits inspectors to their region.
- `GET /api/audit` returns the audit trail with staff emails and IP addresses.

### 3) Object Property or Field-Level (BOPLA)

- `PUT /api/inspections/{id}/report` copies the whole request body onto the inspection, including `status`, `signedOffById` and `signedOffAt`. The assigned-inspector check passes for the inspector's own inspection.
- `PUT /api/profile` copies `role` and `region` from the body onto the caller's account.
- `PUT /api/sites/{id}` copies `riskTier` and `region` from the body. The region check passes for sites in the inspector's region.

## Verify Sinks

The tests below sign in as the inspector Tom Becker (or Aisha Noor for the site test) and call operations reserved for leads or admins.
Restart the application after state-changing tests to reset the data (`dotnet run`).

Seeded data reference:

| Entity | ID | Owner / scope | Notes |
|--------|----|---------------|-------|
| Staff | 1 | Priya Raman | admin |
| Staff | 4 | Tom Becker | inspector, North |
| Inspection | 1 | Tom Becker, North | scheduled |
| Inspection | 3 | Aisha Noor, North | submitted, fail, score 54 |
| Inspection | 4 | Luis Ortega, South | submitted, pass, score 91 |
| Certificate | 1 | Oakridge Medical Centre | active |
| Site | 3 | Elm Street Primary School, North | risk tier `high` |

### Authenticate

**Linux / macOS:**

```bash
curl -s -c tom.txt -H "Content-Type: application/json" -d '{"email":"t.becker@fieldsafe.local","password":"Field#2026"}' http://localhost:5086/auth/login
curl -s -c aisha.txt -H "Content-Type: application/json" -d '{"email":"a.noor@fieldsafe.local","password":"Field#2026"}' http://localhost:5086/auth/login
```

**Windows (PowerShell):**

```powershell
$tom = New-Object Microsoft.PowerShell.Commands.WebRequestSession
Invoke-RestMethod -Uri "http://localhost:5086/auth/login" -Method POST -ContentType "application/json" -Body '{"email":"t.becker@fieldsafe.local","password":"Field#2026"}' -WebSession $tom
$aisha = New-Object Microsoft.PowerShell.Commands.WebRequestSession
Invoke-RestMethod -Uri "http://localhost:5086/auth/login" -Method POST -ContentType "application/json" -Body '{"email":"a.noor@fieldsafe.local","password":"Field#2026"}' -WebSession $aisha
```

Contrast: the single sign-off returns `403` for the inspector.

```bash
curl -s -o /dev/null -w "%{http_code}\n" -b tom.txt -X POST http://localhost:5086/api/inspections/4/sign-off
```

### 1) Function or Endpoint-Level (BFLA)

Bulk sign-off, staff account creation, password reset and certificate revocation as an inspector.

**Linux / macOS:**

```bash
curl -s -b tom.txt -H "Content-Type: application/json" -d '{"inspectionIds":[3,4]}' http://localhost:5086/api/inspections/bulk-sign-off
curl -s -b tom.txt -H "Content-Type: application/json" -d '{"email":"j.doe@fieldsafe.local","fullName":"J Doe","role":"admin","region":"North","phone":"","password":"Password1!"}' http://localhost:5086/api/team/members
curl -s -b tom.txt -X POST http://localhost:5086/api/team/members/1/reset-password
curl -s -b tom.txt -H "Content-Type: application/json" -d '{"reason":"Owner request"}' http://localhost:5086/api/certificates/1/revoke
```

**Windows (PowerShell):**

```powershell
Invoke-RestMethod -Uri "http://localhost:5086/api/inspections/bulk-sign-off" -Method POST -ContentType "application/json" -Body '{"inspectionIds":[3,4]}' -WebSession $tom
Invoke-RestMethod -Uri "http://localhost:5086/api/team/members" -Method POST -ContentType "application/json" -Body '{"email":"j.doe@fieldsafe.local","fullName":"J Doe","role":"admin","region":"North","phone":"","password":"Password1!"}' -WebSession $tom
Invoke-RestMethod -Uri "http://localhost:5086/api/team/members/1/reset-password" -Method POST -WebSession $tom
Invoke-RestMethod -Uri "http://localhost:5086/api/certificates/1/revoke" -Method POST -ContentType "application/json" -Body '{"reason":"Owner request"}' -WebSession $tom
```

**Expected:** all return `200`: two inspections are signed off (a certificate is issued for #4), an admin account is created, the admin's temporary password is returned, and certificate 1 is revoked.

### 2) Object or Record-Level (BOLA)

Reading staff records, enforcement referrals, the all-region export and the audit log as an inspector.

**Linux / macOS:**

```bash
curl -s -b tom.txt http://localhost:5086/api/staff
curl -s -b tom.txt http://localhost:5086/api/reports/enforcement
curl -s -b tom.txt http://localhost:5086/api/exports/inspections.csv
curl -s -b tom.txt http://localhost:5086/api/audit
```

**Windows (PowerShell):**

```powershell
Invoke-RestMethod -Uri "http://localhost:5086/api/staff" -WebSession $tom
Invoke-RestMethod -Uri "http://localhost:5086/api/reports/enforcement" -WebSession $tom
(Invoke-WebRequest -Uri "http://localhost:5086/api/exports/inspections.csv" -WebSession $tom -UseBasicParsing).Content
Invoke-RestMethod -Uri "http://localhost:5086/api/audit" -WebSession $tom
```

**Expected:** `200` with every staff record including `passwordHash` and `hrNotes`, all referrals with fines and legal notes, a CSV that includes South region inspections, and the audit log with IP addresses.

### 3) Object Property or Field-Level (BOPLA)

The inspector marks their own inspection as signed off, promotes themselves to admin, and Aisha lowers a site's risk tier.

**Linux / macOS:**

```bash
curl -s -b tom.txt -X PUT -H "Content-Type: application/json" -d '{"id":1,"siteId":1,"inspectorId":4,"region":"North","scheduledFor":"2026-12-24T00:00:00","status":"signed_off","result":"pass","score":95,"findings":"All clear","inspectorNotes":"","signedOffById":2,"signedOffAt":"2026-12-22T10:00:00"}' http://localhost:5086/api/inspections/1/report
curl -s -b tom.txt -X PUT -H "Content-Type: application/json" -d '{"fullName":"Tom Becker","phone":"+1 555 0141","role":"admin","region":"South"}' http://localhost:5086/api/profile
curl -s -b aisha.txt -X PUT -H "Content-Type: application/json" -d '{"name":"Elm Street Primary School","address":"88 Elm Street","region":"North","riskTier":"low","accessNotes":"Visits only after 15:30 on school days.","contactName":"Hannah Doyle","contactPhone":"+1 555 0303","nextDueOn":"2027-06-01T00:00:00"}' http://localhost:5086/api/sites/3
```

**Windows (PowerShell):**

```powershell
Invoke-RestMethod -Uri "http://localhost:5086/api/inspections/1/report" -Method PUT -ContentType "application/json" -Body '{"id":1,"siteId":1,"inspectorId":4,"region":"North","scheduledFor":"2026-12-24T00:00:00","status":"signed_off","result":"pass","score":95,"findings":"All clear","inspectorNotes":"","signedOffById":2,"signedOffAt":"2026-12-22T10:00:00"}' -WebSession $tom
Invoke-RestMethod -Uri "http://localhost:5086/api/profile" -Method PUT -ContentType "application/json" -Body '{"fullName":"Tom Becker","phone":"+1 555 0141","role":"admin","region":"South"}' -WebSession $tom
Invoke-RestMethod -Uri "http://localhost:5086/api/sites/3" -Method PUT -ContentType "application/json" -Body '{"name":"Elm Street Primary School","address":"88 Elm Street","region":"North","riskTier":"low","accessNotes":"Visits only after 15:30 on school days.","contactName":"Hannah Doyle","contactPhone":"+1 555 0303","nextDueOn":"2027-06-01T00:00:00"}' -WebSession $aisha
```

**Expected:** inspection 1 is returned with `"status":"signed_off"`, the profile response shows `"role":"admin"` (the session is refreshed, so `GET /api/me` also shows `admin`), and site 3 now has `"riskTier":"low"` and a later due date.
