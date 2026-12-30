-- Seeds the initial set of pilot categories for the Belgrade public-space pilot.
-- Idempotent: safe to re-run.
MERGE dbo.Categories AS target
USING (VALUES
    ('lighting', N'Street lighting', 1, 10),
    ('sidewalks', N'Sidewalks and paths', 1, 20),
    ('waste', N'Waste and litter', 1, 30),
    ('parks', N'Parks and green spaces', 1, 40),
    ('accessibility', N'Accessibility', 1, 50),
    ('transit', N'Transit infrastructure', 1, 60),
    ('safety', N'Safety concerns', 1, 70)
) AS source (Slug, Name, IsActive, SortOrder)
ON target.Slug = source.Slug
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Slug, Name, IsActive, SortOrder)
    VALUES (source.Slug, source.Name, source.IsActive, source.SortOrder);
GO
