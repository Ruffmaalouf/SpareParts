using Dapper;
using SpareParts.Infrastructure.Data;

namespace SpareParts.Api.Infrastructure;

/// <summary>
/// Storage for the linked WhatsApp number: a lookup index so repeated deliveries are recognised
/// quickly, a table for photos, voice notes and files, and how far each chat has been read. Adds
/// only; existing rows are untouched.
/// </summary>
public static class WhatsAppSyncMigration
{
    public static void EnsureApplied(ISqlConnectionFactory factory)
    {
        using var conn = factory.CreateConnection();
        conn.Execute(
            @"
IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_OutboundMessages_ProviderMessageId'
      AND object_id = OBJECT_ID('dbo.OutboundMessages'))
BEGIN
    CREATE INDEX IX_OutboundMessages_ProviderMessageId
        ON dbo.OutboundMessages (ProviderMessageId);
END;

IF OBJECT_ID('dbo.WhatsAppMedia', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.WhatsAppMedia
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_WhatsAppMedia PRIMARY KEY,
        MessageId INT NOT NULL,
        TenantId INT NOT NULL,
        MediaType NVARCHAR(20) NOT NULL,
        MimeType NVARCHAR(150) NULL,
        FileName NVARCHAR(255) NULL,
        SourceUrl NVARCHAR(MAX) NULL,
        Content VARBINARY(MAX) NULL,
        DurationSeconds INT NULL,
        Waveform VARCHAR(64) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_WhatsAppMedia_Status DEFAULT (N'Pending'),
        Attempts INT NOT NULL CONSTRAINT DF_WhatsAppMedia_Attempts DEFAULT (0),
        NextAttemptAt DATETIME2(7) NOT NULL CONSTRAINT DF_WhatsAppMedia_NextAttemptAt DEFAULT SYSUTCDATETIME(),
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_WhatsAppMedia_CreatedAt DEFAULT SYSUTCDATETIME(),
        StoredAt DATETIME2(0) NULL,
        CONSTRAINT FK_WhatsAppMedia_OutboundMessages FOREIGN KEY (MessageId) REFERENCES dbo.OutboundMessages (Id)
    );

    CREATE INDEX IX_WhatsAppMedia_MessageId ON dbo.WhatsAppMedia (MessageId);
    CREATE INDEX IX_WhatsAppMedia_Status ON dbo.WhatsAppMedia (Status, NextAttemptAt);
END;

IF OBJECT_ID('dbo.WhatsAppChatReads', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.WhatsAppChatReads
    (
        TenantId INT NOT NULL,
        Phone NVARCHAR(50) NOT NULL,
        LastReadMessageId INT NOT NULL CONSTRAINT DF_WhatsAppChatReads_LastReadMessageId DEFAULT (0),
        ReadThroughAt DATETIME2(0) NOT NULL CONSTRAINT DF_WhatsAppChatReads_ReadThroughAt DEFAULT ('0001-01-01'),
        CONSTRAINT PK_WhatsAppChatReads PRIMARY KEY (TenantId, Phone)
    );

    -- Chats from before unread counts existed start as read.
    INSERT INTO dbo.WhatsAppChatReads (TenantId, Phone, LastReadMessageId)
    SELECT ISNULL(TenantId, 0), RecipientPhone, MAX(Id)
    FROM dbo.OutboundMessages
    GROUP BY ISNULL(TenantId, 0), RecipientPhone;
END;");
    }
}
