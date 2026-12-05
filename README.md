# Tamper-Evident Audit Log Service

## Overview

This project implements a tamper-evident, append-only audit log service using ASP.NET Core Web API and SQL Server.

The service records application events, maintains a SHA-256 hash chain, supports event querying, and verifies the integrity of stored audit records.

## Technology Stack

- C#
- .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- SQL Server
- SHA-256
- xUnit

## Implemented Features

1. Create audit events through a REST API.
2. Store event type, actor, resource, JSON payload, and UTC timestamp.
3. Generate a SHA-256 hash for every audit record.
4. Link records using the previous record's hash.
5. Query records using filters and pagination.
6. Verify the complete audit chain.
7. Detect modified, missing, or inconsistent records.
8. Prevent database UPDATE and DELETE operations using a SQL Server trigger.
9. Validate incoming event data.
10. Unit tests for hash consistency and tampering-related hash behavior.

## Project Structure

```text
Persistent_Assignmnet/
│
├── src/
│  │    ├── AuditLog.Api/
│   │   ├── Controllers/
│   │   ├── Data/
│   │   ├── database/
│   │   │   └── database.sql
│   │   ├── DTOs/
│   │   ├── Helpers/
│   │   ├── Interfaces/
│   │   ├── Models/
│   │   └── Services/
│   └── AuditLog.Api.Tests/
│       └── Helpers/
│           └── AuditHashHelperTests.cs
│
├── docs/
├── ai-usage/
├── README.md
└── ATTESTATION.md

## Database Configuration

The application uses SQL Server LocalDB for local development.

Connection string is configured in `appsettings.json`:

```text
Server=(localdb)\MSSQLLocalDB;Database=AuditLogDb;Trusted_Connection=True;TrustServerCertificate=True;