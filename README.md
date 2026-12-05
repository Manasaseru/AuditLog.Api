# Tamper-Evident Audit Log Service

## 1. Overview

This project implements a tamper-evident, append-only audit log service using ASP.NET Core Web API, Entity Framework Core, and SQL Server.

The service records application events, maintains a SHA-256 hash chain, supports audit-event querying, verifies record integrity, and provides retention, redaction, export, and compliance access reporting capabilities.

The implementation covers three assessment scenarios:

- **Scenario A:** Append-only audit logging and integrity verification.
- **Scenario B:** Retention, structured payload redaction, and verifiable bulk export.
- **Scenario C:** Requirement clarification, client account access recording, and compliance reporting.

## 2. Technology Stack

- C#
- .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- SQL Server
- SQLite in-memory database for automated tests
- SHA-256
- xUnit
- Swagger / OpenAPI

## 3. Implemented Features

### Scenario A — Append-Only Audit Logging

1. Create audit events through a REST API.
2. Store event type, actor, resource, JSON payload, and UTC timestamp.
3. Generate a SHA-256 hash for every audit record.
4. Link records using the previous record's hash.
5. Query records using filters and pagination.
6. Verify the complete audit chain.
7. Detect modified, missing, or inconsistent records.
8. Prevent database UPDATE and DELETE operations using a SQL Server trigger.
9. Validate incoming event data.

### Scenario B — Retention, Redaction and Verifiable Export

1. Archive audit events using a UTC cutoff.
2. Store archival metadata separately from original audit records.
3. Exclude archived records from normal queries by default.
4. Retrieve archived records using the `includeArchived` option.
5. Redact selected nested JSON payload properties.
6. Preserve original audit records and hashes during redaction.
7. Store redaction metadata and separate integrity hashes.
8. Export audit events, archive metadata, and redaction history as a JSON bundle.
9. Generate a SHA-256 checksum for the export payload.
10. Independently verify exported bundles.
11. Detect tampering in exported data.
12. Protect audit, archive, and redaction tables against UPDATE and DELETE operations using SQL Server triggers.

### Scenario C — Compliance Access Reporting

1. Record granted and denied client account access events.
2. Capture actor ID, account ID, operation, outcome, application name, correlation ID, and reason.
3. Generate timestamps on the server in UTC.
4. Reuse the existing append-only audit-event infrastructure.
5. Generate compliance reports using date-range, actor, account, operation, and outcome filters.
6. Support pagination.
7. Include archived audit events in compliance reports.

## 4. Project Structure

```text
Persistent_Assignmnet/
|
|-- src/
|   |-- AuditLog.Api/
|   |   |-- Controllers/
|   |   |-- Data/
|   |   |-- database/
|   |   |   |-- database.sql
|   |   |-- DTOs/
|   |   |-- Helpers/
|   |   |-- Interfaces/
|   |   |-- Models/
|   |   |-- Services/
|   |   |-- Program.cs
|   |   |-- appsettings.json
|   |   |-- AuditLog.Api.csproj
|   |
|   |-- AuditLog.Api.Tests/
|       |-- Helpers/
|       |   |-- AuditHashHelperTests.cs
|       |   |-- SqliteAuditDbContextFactory.cs
|       |-- Services/
|           |-- AuditEventServiceArchivalTests.cs
|           |-- AuditEventServiceRedactionTests.cs
|           |-- AuditEventServiceExportTests.cs
|           |-- AuditEventServiceComplianceTests.cs
|
|-- docs/
|   |-- scenario-b-implementation.md
|   |-- scenario-c-clarification-and-design.md
|   |-- scenario-c-implementation.md
|
|-- ai-usage/
|   |-- AI-USAGE-LOG.md
|
|-- README.md
|-- ATTESTATION.md
```

## 5. Database Configuration

The application uses SQL Server for persistent audit-event storage.

The SQL database setup script is located at:

`src/AuditLog.Api/database/database.sql`

Execute the database script against your SQL Server instance before running the application.

Configure the SQL Server connection string in:

`src/AuditLog.Api/appsettings.json`

Example LocalDB connection string:

```text
Server=(localdb)\MSSQLLocalDB;Database=AuditLogDb;Trusted_Connection=True;TrustServerCertificate=True;
```

Update the connection string according to your local SQL Server environment.

The database script includes the audit-event table and SQL Server append-only protection triggers for audit, archive, and redaction records.

## 6. Running the Application

### Prerequisites

- .NET 10 SDK
- SQL Server or SQL Server LocalDB
- Visual Studio or another .NET-compatible development environment

### Step 1: Clone the repository

```powershell
git clone <repository-url>
cd Persistent_Assignmnet
```

### Step 2: Configure the database

1. Execute `src/AuditLog.Api/database/database.sql`.
2. Configure the connection string in `src/AuditLog.Api/appsettings.json`.
3. Ensure the configured SQL Server database is accessible.

### Step 3: Restore dependencies

```powershell
dotnet restore .\src\AuditLog.Api\AuditLog.Api.csproj
```

### Step 4: Run the API

```powershell
dotnet run --project .\src\AuditLog.Api\AuditLog.Api.csproj
```

### Step 5: Open Swagger

When the application is running in the Development environment, open:

`http://localhost:5216/swagger`

The port may differ depending on the configured launch profile.

## 7. API Endpoints

### Scenario A — Audit Events

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/AuditEvents` | Create an audit event |
| GET | `/api/AuditEvents` | Retrieve audit events with supported filters and pagination |
| GET | `/audit/verify` | Verify the audit hash chain |

### Scenario B — Retention, Redaction and Export

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/AuditEvents/archive` | Archive audit events before a specified cutoff |
| POST | `/api/AuditEvents/{sequenceNumber}/redact` | Create a redacted representation of an event payload |
| GET | `/api/AuditEvents/export` | Generate an export bundle |
| POST | `/api/AuditEvents/export/verify` | Verify an exported bundle |

### Scenario C — Compliance Access Reporting

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/compliance/access` | Record granted or denied client account access |
| GET | `/api/compliance/access/report` | Retrieve filtered and paginated compliance access records |

Example compliance report request:

```text
GET /api/compliance/access/report?actorId=employee-101&accountId=CLIENT-5001&operation=View&outcome=Granted&pageNumber=1&pageSize=20
```

## 8. Automated Testing

The project uses xUnit, Entity Framework Core, and an SQLite in-memory database for automated tests.

Run the complete test suite from the repository root:

```powershell
dotnet test .\src\AuditLog.Api.Tests\AuditLog.Api.Tests.csproj
```

### Test Coverage

| Test Area | Tests |
|---|---:|
| Audit hash helper | 3 |
| Retention and archival | 2 |
| Structured payload redaction | 3 |
| Bulk export and verification | 4 |
| Compliance access reporting | 6 |
| **Total** | **18** |

### Latest Test Results

- Total tests: 18
- Passed: 18
- Failed: 0
- Skipped: 0

The automated tests cover hash generation, archival, redaction, export verification, tampering detection, compliance access recording, report filtering, pagination, and date-range filtering.

SQLite tests use a temporary in-memory database and do not connect to the developer's SQL Server database.

## 9. Manual Validation

The following functionality was also manually verified:

- Audit-event creation and retrieval through Swagger.
- Audit hash-chain verification.
- Detection of modified or inconsistent audit records.
- Archival and retrieval of archived events.
- Redaction without modifying original audit records.
- Export generation and independent verification.
- Detection of tampered export data.
- SQL Server UPDATE and DELETE protection on audit, archive, and redaction tables.
- Granted and denied client account access recording.
- Compliance report filtering and pagination.
- Final audit-chain verification after Scenario C implementation.

The final audit verification confirmed:

```json
{
  "isValid": true,
  "firstInvalidSequenceNumber": null,
  "violationType": null,
  "message": "Audit chain verification successful. No integrity violations found.",
  "verifiedRecords": 6
}
```

## 10. Security Considerations and Known Limitations

This implementation is an engineering assessment prototype and is not presented as a fully production-ready compliance system.

### Append-only protection

SQL Server triggers reject ordinary UPDATE and DELETE operations on the audit, archive, and redaction tables. Production deployments also require appropriate database permissions, restricted administrative access, and operational monitoring.

### Archival

Archival is metadata-based logical archival. Original audit records remain in the audit table and are excluded from normal queries by default. Physical archival storage is not implemented.

### Redaction

Redaction creates a separately stored redacted representation. The original payload remains in the immutable audit table. This does not provide secure erasure of original data.

### Export integrity

The export uses SHA-256 checksums and independent verification. A checksum is not a digital signature and does not independently authenticate the export creator. A trusted signed manifest or independently protected checkpoint would be required for stronger authenticity.

### Compliance access reporting

The current prototype accepts ActorId and Outcome from the API request. Production implementation must derive actor identity from the authenticated principal and record outcomes from a trusted backend authorization decision.

The compliance report endpoint also requires appropriate authentication and regulator-specific authorization before production use.

Operation and outcome filtering currently occurs in application memory after retrieving matching client account events. This should be optimized for large datasets.

## 11. Documentation

Additional implementation and design details are available in the `docs/` directory:

- `scenario-b-implementation.md` — Retention, redaction, and export implementation.
- `scenario-c-clarification-and-design.md` — Requirement clarification, assumptions, and technical design.
- `scenario-c-implementation.md` — Compliance access reporting implementation, tests, and limitations.

AI-assisted activities and engineer validation responsibilities are documented in:

`ai-usage/AI-USAGE-LOG.md`

## 12. Conclusion

The Tamper-Evident Audit Log Service demonstrates append-only audit logging, SHA-256 hash-chain integrity verification, retention and archival, structured payload redaction, verifiable export, and compliance access reporting.

All three assessment scenarios have been implemented and validated at prototype level.

The latest complete automated test execution passed all 18 tests, and final manual audit-chain verification confirmed six valid records with no integrity violations.