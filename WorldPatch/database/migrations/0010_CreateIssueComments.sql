IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'IssueComments' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.IssueComments
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_IssueComments PRIMARY KEY CONSTRAINT DF_IssueComments_Id DEFAULT (NEWID()),
        IssueId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_IssueComments_Issues REFERENCES dbo.Issues (Id),
        UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_IssueComments_Users REFERENCES dbo.Users (Id),
        Body NVARCHAR(2000) NOT NULL,
        ModerationStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_IssueComments_ModerationStatus DEFAULT (N'Published'),
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_IssueComments_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_IssueComments_ModerationStatus CHECK (ModerationStatus IN (N'PendingReview', N'Published', N'Rejected', N'Hidden'))
    );

    CREATE INDEX IX_IssueComments_IssueId_ModerationStatus_CreatedAtUtc
        ON dbo.IssueComments (IssueId, ModerationStatus, CreatedAtUtc, Id);

    CREATE INDEX IX_IssueComments_UserId
        ON dbo.IssueComments (UserId);
END
GO
