IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'IssueFollowers' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.IssueFollowers
    (
        IssueId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_IssueFollowers_Issues REFERENCES dbo.Issues (Id),
        UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_IssueFollowers_Users REFERENCES dbo.Users (Id),
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_IssueFollowers_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_IssueFollowers PRIMARY KEY (IssueId, UserId)
    );

    CREATE INDEX IX_IssueFollowers_UserId
        ON dbo.IssueFollowers (UserId);
END
GO
