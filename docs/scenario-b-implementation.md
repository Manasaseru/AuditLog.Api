
# Scenario B – Retention, Redaction and Verifiable Export

## 1. Overview

Scenario B extends the tamper-evident audit log service with retention and archival, structured payload redaction, and verifiable bulk export.

The implementation preserves the original audit hash chain and stores archival and redaction information separately.

## 2. Retention and Archival

### Implementation

- Records older than a specified UTC cutoff can be archived.
- Archival metadata is stored in `AuditEventArchives`.
- Metadata includes sequence number, archival timestamp, user and reason.
- Original audit records are not physically moved or deleted.
- Normal queries exclude archived records by default.
- Clients can retrieve archived records using `includeArchived=true`.
- Full-chain verification includes archived records.

### API

`POST /api/AuditEvents/archive`

`GET /api/AuditEvents?includeArchived=true`

### Database protection

The `TR_AuditEventArchives_PreventModification` trigger prevents UPDATE and DELETE operations.

## 3. Structured Payload Redaction

### Implementation

Redaction creates a separate representation of the original JSON payload.

- Supports nested JSON properties using dot notation.
- Replaces selected values with `[REDACTED]`.
- Stores redacted JSON paths, original record hash, timestamp, actor and reason.
- Generates a separate SHA-256 redaction hash.
- Preserves the original audit event and its hash.

### API

`POST /api/AuditEvents/{sequenceNumber}/redact`

### Database protection

Redaction history is stored in `AuditEventRedactions`.

The `TR_AuditEventRedactions_PreventModification` trigger prevents UPDATE and DELETE operations.

### Limitation

This implementation provides a redacted representation, not secure erasure. The original payload remains in the immutable audit table. Production use involving legally mandated erasure would require a separate data-protection architecture.

## 4. Verifiable Bulk Export

### Implementation

The export bundle contains:

- Original audit events.
- Archive metadata.
- Redaction history.
- Export schema version.
- Record counts.
- Hash algorithm.
- Genesis hash.
- Final record hash.
- SHA-256 checksum of the serialized payload.

### API

`GET /api/AuditEvents/export`

The export operation verifies the original audit chain before generating the bundle.

### Independent verification

`POST /api/AuditEvents/export/verify`

The verification operation checks:

- Export payload checksum.
- Original audit hash chain.
- Sequence continuity.
- Previous-hash references.
- Individual record hashes.
- Redaction hashes and original record references.
- Archive references.
- Manifest counts and final hash.

Invalid exports are rejected.

### Limitation

The SHA-256 checksum is not a digital signature. An independently trusted manifest, signed checkpoint or equivalent protected reference is needed for stronger authenticity guarantees.

## 5. Automated Testing

Integration tests use EF Core SQLite in-memory databases. The tests do not connect to the developer's SQL Server database.

### Test results

| Test area | Passed |
|---|---:|
| Hash helper | 3 |
| Archival | 2 |
| Redaction | 3 |
| Export and verification | 4 |
| Total | 12 |

All 12 tests passed with zero failures.

### Important test scenarios

- Archive eligible records and prevent duplicate archive entries.
- Exclude archived records from normal queries.
- Retrieve archived records when requested.
- Preserve the original hash chain after archival.
- Redact nested JSON properties.
- Reject nonexistent JSON paths and non-object payloads.
- Preserve original audit records during redaction.
- Verify redaction hashes.
- Generate complete export bundles.
- Detect tampered audit events and redaction metadata.
- Reject export when the original audit chain is corrupted.

## 6. SQL Server Trigger Validation

The following protections were manually verified against the SQL Server database:

| Table | UPDATE protection | DELETE protection |
|---|---|---|
| AuditEvents | Error 50001 | Error 50001 |
| AuditEventArchives | Error 50002 | Error 50002 |
| AuditEventRedactions | Error 50003 | Error 50003 |

All six manual checks were rejected by their respective append-only triggers.

## 7. Summary

Scenario B extends the original audit logging prototype with retention metadata, redacted payload representations, bulk export and independent integrity verification.

The original audit records remain unchanged throughout these operations.

The implementation has passed 12 automated tests and the six manual SQL Server trigger checks.
