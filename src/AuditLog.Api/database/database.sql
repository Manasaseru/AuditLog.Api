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