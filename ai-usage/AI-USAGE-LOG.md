# AI Usage Log – Tamper-Evident Audit Log Service

## 1. Purpose

AI tools were used as engineering assistants during the development of the Tamper-Evident Audit Log Service.

The objective was to accelerate requirement understanding, implementation planning, coding, debugging, test preparation, documentation, and validation.

AI was used as an assistant rather than an autonomous implementation system. The engineer retained responsibility for reviewing suggestions, making implementation decisions, integrating code, executing commands, testing functionality, and validating results.

## 2. AI-Assisted Activities

| Area | AI Assistance | Engineer Action |
|---|---|---|
| Requirement analysis | Helped break down assessment requirements into implementation tasks | Reviewed requirements and selected implementation scope |
| Architecture | Suggested separation into Controllers, Services, Interfaces, Models, DTOs, Data, and Helpers | Reviewed and integrated the project structure |
| Database design | Assisted with SQL table definitions, constraints, indexes, and append-only triggers | Executed SQL scripts and verified database behavior |
| API development | Assisted with request/response DTOs, controller endpoints, validation, and service implementation | Integrated code and tested API functionality |
| Hash-chain implementation | Assisted with SHA-256 hash generation and previous-hash linking | Reviewed implementation and verified stored records |
| Hash improvement | Identified ambiguity in delimiter-based hash input and suggested length-prefixed binary encoding | Reviewed and integrated the improved hash implementation |
| Query functionality | Assisted with filtering and pagination implementation | Tested query parameters and date-range validation |
| Integrity verification | Assisted with sequence, previous-hash, and record-hash verification logic | Tested successful verification and tampering scenarios |
| Unit testing | Suggested xUnit tests for deterministic hashing and changed input values | Created and executed automated tests |
| Troubleshooting | Assisted with .NET build errors, project configuration, SQLite compatibility, and Git repository organization | Executed commands, reviewed outputs, and applied corrections |
| Documentation | Assisted with README, architecture documentation, implementation plan, requirements, and AI usage log | Reviewed and updated repository documentation |

## 3. Scenario A – Append-Only Audit Log and Integrity Verification

### AI-Assisted Activities

- Requirement decomposition for the append-only audit logging service.
- Suggested the audit-event entity and database structure.
- Assisted with SHA-256 hash generation and sequential hash linking.
- Assisted with service-layer and REST API implementation.
- Suggested validation and filtering approaches.
- Assisted with the design of the audit-chain verification operation.
- Suggested SQL Server triggers to prevent UPDATE and DELETE operations.

### Engineer Implementation and Validation

The engineer integrated and executed the application and performed the following validation activities:

- Created the SQL Server database and audit-event table.
- Created audit records through the REST API.
- Queried audit events using filters and pagination.
- Verified the sequential hash-chain structure.
- Tested integrity verification.
- Tested detection of modified records and missing sequence numbers.
- Verified that the complete audit chain could be checked successfully.

The original audit-event records were retained as append-only records.

## 4. Scenario B – Retention, Redaction and Verifiable Export

AI assistance was used to extend the original audit log service while preserving the original audit-event hash chain.

### 4.1 Retention and Archival

**AI assistance:**

- Suggested metadata-based archival.
- Assisted with the archive entity and EF Core configuration.
- Assisted with cutoff-based archival service implementation.
- Suggested query filtering for archived records.
- Assisted with the archive API endpoint.

**Engineer implementation and validation:**

- Created the `AuditEventArchives` table.
- Implemented archival using a UTC cutoff.
- Stored archival timestamp, user, sequence number, and reason.
- Added `includeArchived` query functionality.
- Tested archival through Swagger.
- Verified that normal queries excluded archived records.
- Verified that archived records remained retrievable.
- Confirmed that the original hash chain remained valid after archival.
- Tested duplicate archival prevention through automated tests.

### 4.2 Structured Payload Redaction

**AI assistance:**

- Suggested maintaining redacted representations separately from original audit records.
- Assisted with nested JSON property redaction using dot notation.
- Assisted with redaction request and response DTOs.
- Suggested a separate SHA-256 hash for redaction records.
- Assisted with redaction validation and error handling.

**Engineer implementation and validation:**

- Created the `AuditEventRedactions` table.
- Implemented nested JSON property redaction.
- Replaced selected values with `[REDACTED]`.
- Stored original record hash, redacted payload, JSON paths, redaction timestamp, actor, and reason.
- Generated separate redaction integrity hashes.
- Tested redaction through Swagger.
- Verified that original audit-event records and hashes remained unchanged.
- Tested nonexistent JSON paths.
- Tested non-object JSON payload rejection.
- Verified redaction hash calculations through automated tests.

### 4.3 Verifiable Bulk Export

**AI assistance:**

- Assisted with the export bundle structure.
- Suggested including audit events, archive metadata, and redaction history.
- Assisted with the SHA-256 payload checksum and verification manifest.
- Assisted with independent export verification.
- Suggested positive and negative integrity tests.

**Engineer implementation and validation:**

- Implemented JSON bulk export.
- Included original audit events, archival metadata, and redaction history.
- Added schema version and record counts.
- Included genesis hash and final record hash.
- Generated a SHA-256 checksum for the serialized export payload.
- Implemented independent export verification.
- Tested successful export generation.
- Tested independent verification of the exported bundle.
- Modified exported audit-event data and confirmed detection.
- Modified exported redaction metadata and confirmed detection.
- Simulated corruption of the original audit chain and confirmed that export was rejected.

### 4.4 SQL Server Append-Only Protection

AI assistance was used to design additional SQL Server triggers protecting archive and redaction metadata.

The engineer created and manually tested the following protections:

| Table | Operation | Result |
|---|---|---|
| AuditEvents | UPDATE | Rejected – Error 50001 |
| AuditEvents | DELETE | Rejected – Error 50001 |
| AuditEventArchives | UPDATE | Rejected – Error 50002 |
| AuditEventArchives | DELETE | Rejected – Error 50002 |
| AuditEventRedactions | UPDATE | Rejected – Error 50003 |
| AuditEventRedactions | DELETE | Rejected – Error 50003 |

All six operations were manually tested against the SQL Server database and rejected by their respective triggers.

## 5. Scenario C – Compliance Access Reporting

The original requirement was:

> Regulators need to be able to audit access to client account data.

The requirement was intentionally under-specified. AI assistance was used to identify ambiguities, prepare clarification questions, define prototype assumptions, and translate the clarified requirement into an implementation design.

### 5.1 Requirement Clarification and Design

**AI assistance:**

- Identified questions about successful and denied access attempts.
- Suggested defining supported operations such as View, Search, and Export.
- Assisted in identifying required event details, including actor, account, operation, outcome, timestamp, application, and correlation ID.
- Suggested report filters and pagination.
- Assisted with the clarified working requirement and technical design documentation.
- Helped identify production security requirements and scope boundaries.

**Engineer decisions:**

- Selected a prototype scope that records both granted and denied access.
- Selected View, Search, and Export as supported operations.
- Reused the existing `AuditEvents` table and audit hash-chain infrastructure.
- Selected server-generated UTC timestamps.
- Selected filters for date range, actor, account, operation, and outcome.
- Documented assumptions, acceptance criteria, risks, and excluded production integrations.

Detailed clarification and design decisions are documented in `docs/scenario-c-clarification-and-design.md`.

### 5.2 Implementation

**AI assistance:**

- Assisted with request and response DTO design.
- Suggested the service methods for recording account access and generating compliance reports.
- Assisted with mapping access outcomes to audit event types.
- Suggested filtering and pagination logic.
- Assisted with controller endpoint implementation.
- Suggested automated test scenarios.

**Engineer implementation and validation:**

- Created `CreateClientAccountAccessRequest`.
- Created `ComplianceAccessReportRequest`.
- Created `ComplianceAccessReportResponse`.
- Extended `IAuditEventService` and `AuditEventService`.
- Created `ComplianceAccessController`.
- Implemented `POST /api/compliance/access`.
- Implemented `GET /api/compliance/access/report`.
- Recorded granted access as `ClientAccountAccessGranted`.
- Recorded denied access as `ClientAccountAccessDenied`.
- Stored operation and outcome information in the event payload.
- Reused the existing append-only hash chain.
- Included archived events in compliance reports.
- Implemented date-range, actor, account, operation, and outcome filters.
- Implemented pagination.

### 5.3 Manual Validation

The engineer executed the API through Swagger and verified:

- Successful creation of a granted access event.
- Successful creation of a denied access event.
- Correct event type, actor, account, and payload details.
- Compliance report filtering by actor and account.
- Compliance report filtering by operation and outcome.
- Successful retrieval of matching records.
- Correct audit-chain linking for the newly recorded events.
- Successful final audit-chain verification.

Final verification response confirmed:

- `isValid`: true
- `verifiedRecords`: 6
- No integrity violations.

### 5.4 Scope Boundaries and Limitations

The prototype does not include actual client application integration, identity-provider integration, production authorization middleware, regulator-specific authorization, field-level access tracking, or regulatory certification.

The current API accepts ActorId and Outcome from the request body. These values must not be trusted as authoritative in production. Events should be generated from a trusted backend authorization boundary, with actor identity derived from the authenticated principal and outcome determined by the actual authorization decision.

The report currently loads matching events before applying operation and outcome filters and pagination in memory. This is acceptable for the prototype but requires optimization for large datasets.

Detailed implementation scope and limitations are documented in `docs/scenario-c-implementation.md`.

## 6. Automated Testing

AI assistance was used to design test scenarios and prepare xUnit test implementations.

The engineer created and executed automated tests using:

- xUnit
- Entity Framework Core
- SQLite in-memory database
- The actual `AuditEventService` implementation

SQLite integration tests use a separate temporary database and do not connect to the developer's existing SQL Server database.

### Test Results

| Test Area | Tests Passed |
|---|---:|
| Audit hash helper | 3 |
| Retention and archival | 2 |
| Structured payload redaction | 3 |
| Bulk export and verification | 4 |
| Compliance access reporting | 6 |
| **Total** | **18** |

**Latest complete test execution:**

- Total tests: 18
- Passed: 18
- Failed: 0
- Skipped: 0

### Important Test Scenarios

- Deterministic SHA-256 hash generation.
- Different hashes when event data changes.
- Hash handling for delimiter characters.
- Archiving records before a specified cutoff.
- Prevention of duplicate archive entries.
- Exclusion of archived records from normal queries.
- Retrieval of archived records when requested.
- Preservation of the original hash chain.
- Nested JSON property redaction.
- Rejection of nonexistent JSON paths.
- Rejection of non-object JSON payloads.
- Preservation of original audit records during redaction.
- Independent redaction hash verification.
- Complete export bundle generation.
- Independent export bundle verification.
- Detection of tampered audit-event data.
- Detection of tampered redaction metadata.
- Rejection of export when the original audit chain is corrupted.
- Recording granted client account access.
- Recording denied client account access.
- Filtering compliance reports by actor and account.
- Filtering compliance reports by operation and outcome.
- Compliance report pagination.
- Compliance report date-range filtering.

## 7. Troubleshooting and Engineering Decisions

AI assistance was used to investigate and resolve development issues, including:

- .NET project configuration and build errors.
- Visual Studio project organization.
- Git file movement and staging.
- SQL Server database setup.
- SQLite compatibility with SQL Server-specific EF Core column mappings.
- Test-data cutoff corrections.
- API execution and Swagger validation.

The engineer executed the suggested commands, reviewed their outputs, and applied the relevant corrections.

## 8. Limitations and Engineering Responsibility

AI-generated suggestions were not treated as automatically correct or production-ready.

The engineer remains responsible for:

- Understanding the assessment requirements.
- Reviewing generated code before integration.
- Making implementation and architecture decisions.
- Validating database operations and API responses.
- Executing builds and automated tests.
- Identifying security and integrity limitations.
- Maintaining accurate implementation and test documentation.

### Known Implementation Limitations

**Archival**

The current implementation uses metadata-based logical archival. Archived audit records remain in the original audit table and are excluded from normal queries by default. This prototype does not physically move records into separate archival storage.

**Redaction**

The current implementation creates a separately stored redacted representation. The original payload remains in the immutable audit table. This does not provide secure erasure of original personal data.

**Export Integrity**

The export uses SHA-256 checksums and independent verification. A checksum is not a digital signature and does not independently authenticate the export creator. Stronger authenticity requires a trusted signed manifest or independently protected checkpoint.

**Database Protection**

SQL Server triggers prevent ordinary UPDATE and DELETE operations on the three audit-related tables. Stronger production protection would also require restricted database permissions, controlled administrative access, independent integrity checkpoints, and appropriate operational monitoring.

**Compliance Reporting**

The current compliance reporting API is a prototype. It does not yet implement regulator-specific authentication and authorization. Actor identity and access outcomes are currently accepted from the caller and must be derived from trusted server-side authentication and authorization decisions in production.

The report's operation and outcome filtering currently takes place in application memory, which may require optimization for large datasets.

## 9. Final Implementation Status

The assessment scenarios have been implemented and validated at prototype level:

- Scenario A: Append-only audit logging and integrity verification.
- Scenario B: Retention and archival, structured payload redaction, bulk export, and independent export verification.
- Scenario C: Requirement clarification, compliance access event recording, and filterable, paginated compliance reporting.

### Final Validation Summary

| Validation | Result |
|---|---|
| API build | Successful |
| Automated tests | 18 passed, 0 failed |
| Scenario A manual verification | Completed |
| Scenario B manual verification | Completed |
| Scenario B SQL Server trigger checks | 6 operations rejected as expected |
| Scenario C granted access recording | Successful |
| Scenario C denied access recording | Successful |
| Scenario C compliance reporting | Successful |
| Final audit-chain verification | Valid, 6 records verified |

## 10. Conclusion

AI was used as an engineering productivity assistant for requirement decomposition, architecture guidance, implementation support, troubleshooting, test preparation, and documentation.

The engineer retained ownership of the implementation and validated the application using API execution, SQL Server operations, SQLite-based automated integration tests, and integrity verification.

The final automated test execution resulted in 18 passed and 0 failed tests. Manual validation also confirmed successful Scenario C access recording and compliance reporting, a valid six-record audit chain, and six SQL Server append-only trigger checks.