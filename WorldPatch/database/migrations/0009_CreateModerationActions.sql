-- Adds moderation audit trail table for immutable moderator decisions.
IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'ModerationActions' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.ModerationActions
    (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ModerationActions PRIMARY KEY,
        IssueId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_ModerationActions_Issues REFERENCES dbo.Issues (Id),
        ModeratorUserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_ModerationActions_Users REFERENCES dbo.Users (Id),
        Action NVARCHAR(30) NOT NULL,
        Reason NVARCHAR(500) NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_ModerationActions_CreatedAtUtc DEFAULT (SYSUTCDATETIME())
    );

    CREATE INDEX IX_ModerationActions_IssueId_CreatedAtUtc
        ON dbo.ModerationActions (IssueId, CreatedAtUtc DESC);
END
GO
