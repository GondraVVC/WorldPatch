IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'IssueFlags' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.IssueFlags
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_IssueFlags PRIMARY KEY CONSTRAINT DF_IssueFlags_Id DEFAULT (NEWID()),
        IssueId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_IssueFlags_Issues REFERENCES dbo.Issues (Id),
        ReporterUserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_IssueFlags_Users REFERENCES dbo.Users (Id),
        Reason NVARCHAR(1000) NOT NULL,
        ReviewStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_IssueFlags_ReviewStatus DEFAULT (N'PendingReview'),
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_IssueFlags_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_IssueFlags_ReviewStatus CHECK (ReviewStatus IN (N'PendingReview', N'Reviewed', N'Rejected'))
    );

    CREATE INDEX IX_IssueFlags_IssueId_ReviewStatus_CreatedAtUtc
        ON dbo.IssueFlags (IssueId, ReviewStatus, CreatedAtUtc, Id);

    CREATE INDEX IX_IssueFlags_ReporterUserId
        ON dbo.IssueFlags (ReporterUserId);
END
GO
