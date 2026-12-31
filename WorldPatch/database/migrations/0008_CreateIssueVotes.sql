-- Creates per-user issue votes with one-vote-per-user uniqueness.
IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'IssueVotes' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.IssueVotes
    (
        IssueId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_IssueVotes_Issues REFERENCES dbo.Issues (Id),
        UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_IssueVotes_Users REFERENCES dbo.Users (Id),
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_IssueVotes_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_IssueVotes PRIMARY KEY (IssueId, UserId)
    );

    CREATE INDEX IX_IssueVotes_UserId
        ON dbo.IssueVotes (UserId);
END
GO
