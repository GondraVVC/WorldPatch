-- Splits the single Issues.Status column into two independent state machines
-- per spec WP-014 and the architecture data model:
--   PublicationStatus: PendingReview, Published, Rejected, Hidden
--   ResolutionStatus:  Open, Acknowledged, InProgress, Resolved, Reopened
-- IssueStatusHistory is reshaped to StatusType/OldValue/NewValue/Reason so
-- every transition of either state machine is recorded.

IF COL_LENGTH('dbo.Issues', 'PublicationStatus') IS NULL
BEGIN
    ALTER TABLE dbo.Issues ADD
 PublicationStatus NVARCHAR(20) NOT NULL
     CONSTRAINT DF_Issues_PublicationStatus DEFAULT (N'PendingReview'),
        ResolutionStatus  NVARCHAR(20) NOT NULL
     CONSTRAINT DF_Issues_ResolutionStatus DEFAULT (N'Open');
END
GO

IF COL_LENGTH('dbo.Issues', 'Status') IS NOT NULL
BEGIN
    EXEC (N'
        UPDATE dbo.Issues
 SET PublicationStatus = CASE Status
         WHEN N''Pending''  THEN N''PendingReview''
  WHEN N''Resolved'' THEN N''Published''
  ELSE Status
            END,
     ResolutionStatus = CASE Status
  WHEN N''Resolved'' THEN N''Resolved''
  ELSE N''Open''
     END;');
END
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Issues_Status_CreatedAtUtc' AND object_id = OBJECT_ID('dbo.Issues'))
    DROP INDEX IX_Issues_Status_CreatedAtUtc ON dbo.Issues;
IF OBJECT_ID('dbo.CK_Issues_Status', 'C') IS NOT NULL
    ALTER TABLE dbo.Issues DROP CONSTRAINT CK_Issues_Status;
IF OBJECT_ID('dbo.DF_Issues_Status', 'D') IS NOT NULL
    ALTER TABLE dbo.Issues DROP CONSTRAINT DF_Issues_Status;
GO

IF COL_LENGTH('dbo.Issues', 'Status') IS NOT NULL
    ALTER TABLE dbo.Issues DROP COLUMN Status;
GO

IF OBJECT_ID('dbo.CK_Issues_PublicationStatus', 'C') IS NULL
    ALTER TABLE dbo.Issues ADD CONSTRAINT CK_Issues_PublicationStatus
        CHECK (PublicationStatus IN (N'PendingReview', N'Published', N'Rejected', N'Hidden'));

IF OBJECT_ID('dbo.CK_Issues_ResolutionStatus', 'C') IS NULL
    ALTER TABLE dbo.Issues ADD CONSTRAINT CK_Issues_ResolutionStatus
        CHECK (ResolutionStatus IN (N'Open', N'Acknowledged', N'InProgress', N'Resolved', N'Reopened'));

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Issues_PublicationStatus_CategoryId_CreatedAtUtc' AND object_id = OBJECT_ID('dbo.Issues'))
    CREATE INDEX IX_Issues_PublicationStatus_CategoryId_CreatedAtUtc
        ON dbo.Issues (PublicationStatus, CategoryId, CreatedAtUtc DESC);
GO

IF COL_LENGTH('dbo.IssueStatusHistory', 'StatusType') IS NULL
BEGIN
    ALTER TABLE dbo.IssueStatusHistory ADD
        StatusType NVARCHAR(20)  NULL,
 OldValue   NVARCHAR(20)  NULL,
        NewValue   NVARCHAR(20)  NULL,
        Reason     NVARCHAR(500) NULL;
END
GO

IF COL_LENGTH('dbo.IssueStatusHistory', 'Status') IS NOT NULL
BEGIN
    EXEC (N'
        UPDATE dbo.IssueStatusHistory
        SET StatusType = CASE Status WHEN N''Resolved'' THEN N''Resolution'' ELSE N''Publication'' END,
            NewValue   = CASE Status WHEN N''Pending''  THEN N''PendingReview'' ELSE Status END;');
END
GO

IF OBJECT_ID('dbo.CK_IssueStatusHistory_Status', 'C') IS NOT NULL
    ALTER TABLE dbo.IssueStatusHistory DROP CONSTRAINT CK_IssueStatusHistory_Status;
GO

IF COL_LENGTH('dbo.IssueStatusHistory', 'Status') IS NOT NULL
    ALTER TABLE dbo.IssueStatusHistory DROP COLUMN Status;
GO

ALTER TABLE dbo.IssueStatusHistory ALTER COLUMN StatusType NVARCHAR(20) NOT NULL;
ALTER TABLE dbo.IssueStatusHistory ALTER COLUMN NewValue   NVARCHAR(20) NOT NULL;
GO

IF OBJECT_ID('dbo.CK_IssueStatusHistory_StatusType', 'C') IS NULL
    ALTER TABLE dbo.IssueStatusHistory ADD CONSTRAINT CK_IssueStatusHistory_StatusType
 CHECK (StatusType IN (N'Publication', N'Resolution'));
GO
