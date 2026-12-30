-- Adds geography location and optimistic-concurrency rowversion support
-- for Issues (completes remaining M2 schema gaps).

IF COL_LENGTH('dbo.Issues', 'Location') IS NULL
BEGIN
    ALTER TABLE dbo.Issues
        ADD Location geography NULL;
END
GO

IF COL_LENGTH('dbo.Issues', 'Location') IS NOT NULL
BEGIN
    UPDATE dbo.Issues
    SET Location = geography::Point(CAST(Latitude AS float), CAST(Longitude AS float), 4326)
    WHERE Location IS NULL;
END
GO

IF COL_LENGTH('dbo.Issues', 'Location') IS NOT NULL
AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Issues') AND name = 'Location' AND is_nullable = 1)
BEGIN
    ALTER TABLE dbo.Issues
        ALTER COLUMN Location geography NOT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.Issues')
      AND name = 'SIX_Issues_Location'
)
BEGIN
    CREATE SPATIAL INDEX SIX_Issues_Location
        ON dbo.Issues(Location)
        USING GEOGRAPHY_AUTO_GRID;
END
GO

IF COL_LENGTH('dbo.Issues', 'RowVersion') IS NULL
BEGIN
    ALTER TABLE dbo.Issues
        ADD RowVersion rowversion NOT NULL;
END
GO
