-- Creates the Issues and IssueStatusHistory tables used to track reported
-- public-space problems. New issues start as "Pending" and require
-- moderator approval before becoming publicly visible (see M3/M5); this
-- migration only establishes the schema and initial Pending state.
IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'Issues' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.Issues
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Issues PRIMARY KEY CONSTRAINT DF_Issues_Id DEFAULT (NEWID()),
 Title     NVARCHAR(200)    NOT NULL,
        Description      NVARCHAR(2000)   NOT NULL,
 CategoryId       INT NOT NULL CONSTRAINT FK_Issues_Categories REFERENCES dbo.Categories (Id),
        ReportedByUserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Issues_Users REFERENCES dbo.Users (Id),
        Latitude  DECIMAL(9, 6)    NOT NULL,
        Longitude        DECIMAL(9, 6)    NOT NULL,
 Status    NVARCHAR(20)     NOT NULL CONSTRAINT DF_Issues_Status DEFAULT (N'Pending'),
        CreatedAtUtc     DATETIME2        NOT NULL CONSTRAINT DF_Issues_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc     DATETIME2        NOT NULL CONSTRAINT DF_Issues_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
 CONSTRAINT CK_Issues_Status CHECK (Status IN (N'Pending', N'Published', N'Rejected', N'Resolved', N'Hidden')),
        CONSTRAINT CK_Issues_Latitude CHECK (Latitude BETWEEN -90 AND 90),
 CONSTRAINT CK_Issues_Longitude CHECK (Longitude BETWEEN -180 AND 180)
    );

    CREATE INDEX IX_Issues_ReportedByUserId
        ON dbo.Issues (ReportedByUserId);

    CREATE INDEX IX_Issues_CategoryId
        ON dbo.Issues (CategoryId);

    -- Supports the M3 public discovery query: published issues only, newest first.
    CREATE INDEX IX_Issues_Status_CreatedAtUtc
        ON dbo.Issues (Status, CreatedAtUtc DESC);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'IssueStatusHistory' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.IssueStatusHistory
    (
        Id       INT IDENTITY(1,1)  NOT NULL CONSTRAINT PK_IssueStatusHistory PRIMARY KEY,
        IssueId         UNIQUEIDENTIFIER   NOT NULL CONSTRAINT FK_IssueStatusHistory_Issues REFERENCES dbo.Issues (Id),
        Status   NVARCHAR(20)       NOT NULL,
        ChangedByUserId UNIQUEIDENTIFIER   NOT NULL CONSTRAINT FK_IssueStatusHistory_Users REFERENCES dbo.Users (Id),
        ChangedAtUtc    DATETIME2          NOT NULL CONSTRAINT DF_IssueStatusHistory_ChangedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_IssueStatusHistory_Status CHECK (Status IN (N'Pending', N'Published', N'Rejected', N'Resolved', N'Hidden'))
    );

    CREATE INDEX IX_IssueStatusHistory_IssueId_ChangedAtUtc
        ON dbo.IssueStatusHistory (IssueId, ChangedAtUtc DESC);
END
GO
