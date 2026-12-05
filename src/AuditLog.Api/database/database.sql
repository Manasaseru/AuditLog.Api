IF DB_ID(N'AuditLogDb') IS NULL
BEGIN
    CREATE DATABASE AuditLogDb;
END;
GO

USE AuditLogDb;
GO

IF OBJECT_ID(N'dbo.AuditEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditEvents
    (
        Id BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_AuditEvents PRIMARY KEY,

        SequenceNumber BIGINT NOT NULL,
        EventType NVARCHAR(100) NOT NULL,
        ActorId NVARCHAR(100) NOT NULL,
        ResourceType NVARCHAR(100) NOT NULL,
        ResourceId NVARCHAR(100) NOT NULL,
        PayloadJson NVARCHAR(MAX) NOT NULL,
        TimestampUtc DATETIME2(7) NOT NULL,
        PreviousHash CHAR(64) NOT NULL,
        RecordHash CHAR(64) NOT NULL,

        CONSTRAINT UQ_AuditEvents_SequenceNumber
            UNIQUE (SequenceNumber),

        CONSTRAINT UQ_AuditEvents_RecordHash
            UNIQUE (RecordHash)
    );
END;
GO

CREATE INDEX IX_AuditEvents_ActorId_SequenceNumber
ON dbo.AuditEvents (ActorId, SequenceNumber);
GO

CREATE INDEX IX_AuditEvents_Resource_SequenceNumber
ON dbo.AuditEvents (ResourceType, ResourceId, SequenceNumber);
GO

CREATE INDEX IX_AuditEvents_EventType_SequenceNumber
ON dbo.AuditEvents (EventType, SequenceNumber);
GO

CREATE INDEX IX_AuditEvents_TimestampUtc_SequenceNumber
ON dbo.AuditEvents (TimestampUtc, SequenceNumber);
GO

CREATE OR ALTER TRIGGER dbo.TR_AuditEvents_PreventModification
ON dbo.AuditEvents
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    THROW 50001,
        'Audit events are append-only. Updates and deletes are not allowed.',
        1;
END;
GO

-- Scenario B: Archive metadata
IF OBJECT_ID(N'dbo.AuditEventArchives', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditEventArchives
    (
        Id BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_AuditEventArchives PRIMARY KEY,

        SequenceNumber BIGINT NOT NULL,

        ArchivedAtUtc DATETIME2(7) NOT NULL,

        ArchivedBy NVARCHAR(100) NOT NULL,

        Reason NVARCHAR(1000) NOT NULL,

        CONSTRAINT UQ_AuditEventArchives_SequenceNumber
            UNIQUE (SequenceNumber),

        CONSTRAINT FK_AuditEventArchives_AuditEvents
            FOREIGN KEY (SequenceNumber)
            REFERENCES dbo.AuditEvents (SequenceNumber)
            ON DELETE NO ACTION
    );
END;
GO


-- Scenario B: Structured payload redaction history
IF OBJECT_ID(N'dbo.AuditEventRedactions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditEventRedactions
    (
        Id BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_AuditEventRedactions PRIMARY KEY,

        SequenceNumber BIGINT NOT NULL,
        OriginalRecordHash CHAR(64) NOT NULL,
        RedactedPayloadJson NVARCHAR(MAX) NOT NULL,
        RedactedJsonPathsJson NVARCHAR(MAX) NOT NULL,
        RedactedAtUtc DATETIME2(7) NOT NULL,
        RedactedBy NVARCHAR(100) NOT NULL,
        Reason NVARCHAR(1000) NOT NULL,
        RedactionHash CHAR(64) NOT NULL,

        CONSTRAINT FK_AuditEventRedactions_AuditEvents
            FOREIGN KEY (SequenceNumber)
            REFERENCES dbo.AuditEvents (SequenceNumber)
            ON DELETE NO ACTION
    );

    CREATE INDEX IX_AuditEventRedactions_SequenceNumber
        ON dbo.AuditEventRedactions (SequenceNumber);
END;
GO

-- Protect archive metadata from UPDATE and DELETE
CREATE OR ALTER TRIGGER dbo.TR_AuditEventArchives_PreventModification
ON dbo.AuditEventArchives
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    THROW 50002,
        'Audit archival metadata is append-only. Updates and deletes are not allowed.',
        1;
END;
GO

-- Protect redaction history from UPDATE and DELETE
CREATE OR ALTER TRIGGER dbo.TR_AuditEventRedactions_PreventModification
ON dbo.AuditEventRedactions
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    THROW 50003,
        'Audit redaction history is append-only. Updates and deletes are not allowed.',
        1;
END;
GO