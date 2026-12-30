-- Creates the IssueImages table used to store uploaded photos attached to a
-- reported issue. Images may only be attached while the issue is Pending
-- (enforced in the Application layer); this migration only establishes the
-- schema. StorageKey is an opaque identifier resolved by IImageStorage
-- (e.g. a relative file path on local disk, or a blob name in cloud storage).
IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'IssueImages' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.IssueImages
    (
        Id      UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_IssueImages PRIMARY KEY CONSTRAINT DF_IssueImages_Id DEFAULT (NEWID()),
        IssueId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_IssueImages_Issues REFERENCES dbo.Issues (Id),
        StorageKey     NVARCHAR(400)    NOT NULL,
 ContentType    NVARCHAR(50)     NOT NULL,
        FileSizeBytes  INT       NOT NULL,
        SortOrder      INT       NOT NULL CONSTRAINT DF_IssueImages_SortOrder DEFAULT (0),
        CreatedAtUtc   DATETIME2        NOT NULL CONSTRAINT DF_IssueImages_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_IssueImages_ContentType CHECK (ContentType IN (N'image/jpeg', N'image/png', N'image/webp')),
 CONSTRAINT CK_IssueImages_FileSizeBytes CHECK (FileSizeBytes > 0)
    );

    -- Supports listing an issue's images in order.
    CREATE INDEX IX_IssueImages_IssueId_SortOrder
 ON dbo.IssueImages (IssueId, SortOrder);
END
GO
