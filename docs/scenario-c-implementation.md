# Scenario C — Compliance Access Reporting

## 1. Objective

Implement a prototype that records and reports access to client account data for compliance auditing.

The original requirement was intentionally ambiguous:

> Regulators need to be able to audit access to client account data.

The requirement was clarified before implementation by identifying questions around access outcomes, operations, actor identity, report filters, timestamps, and security.

Detailed clarification and assumptions are documented in `scenario-c-clarification-and-design.md`.

## 2. Clarified Working Requirement

The prototype records client account access attempts, including both successful and denied access.

Each event captures:

- Actor ID
- Client account ID
- Operation (View, Search, Export)
- Outcome (Granted or Denied)
- Application name
- Correlation ID
- Optional reason
- Server-generated UTC timestamp

Compliance users can retrieve access records using filters such as date range, actor, account, operation, and outcome. Results support pagination.

## 3. Design Decisions

### Reuse the existing audit infrastructure

Scenario C reuses the existing `AuditEvents` table and `AuditEventService`.

This avoids creating a separate audit storage mechanism and ensures client account access events participate in the existing append-only SHA-256 hash chain.

### Event representation

Client account access events use:

- ResourceType: `ClientAccount`
- ResourceId: Client account identifier
- EventType: `ClientAccountAccessGranted`