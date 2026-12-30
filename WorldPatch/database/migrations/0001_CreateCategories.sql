-- Creates the Categories table used to classify issues.
IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'Categories' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.Categories
    (
        Id   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
        Slug        NVARCHAR(100)     NOT NULL,
        Name        NVARCHAR(200)     NOT NULL,
        IsActive    BIT NOT NULL CONSTRAINT DF_Categories_IsActive DEFAULT (1),
        SortOrder   INT        NOT NULL CONSTRAINT DF_Categories_SortOrder DEFAULT (0),
 CONSTRAINT UQ_Categories_Slug UNIQUE (Slug)
    );

    CREATE INDEX IX_Categories_IsActive_SortOrder
        ON dbo.Categories (IsActive, SortOrder);
END
GO
