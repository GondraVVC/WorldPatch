-- Creates Users, UserExternalLogins and UserRoles tables for OIDC-based identity.
-- Passwords are never stored here; only local profile and provider issuer/subject mappings.
IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'Users' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.Users
    (
        Id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Users PRIMARY KEY CONSTRAINT DF_Users_Id DEFAULT (NEWID()),
        DisplayName     NVARCHAR(200)    NOT NULL,
        CreatedAtUtc    DATETIME2        NOT NULL CONSTRAINT DF_Users_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        IsActive BIT       NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1)
    );
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'UserExternalLogins' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.UserExternalLogins
    (
 Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserExternalLogins PRIMARY KEY,
        UserId      UNIQUEIDENTIFIER  NOT NULL CONSTRAINT FK_UserExternalLogins_Users REFERENCES dbo.Users (Id),
        Issuer      NVARCHAR(200)     NOT NULL,
        Subject     NVARCHAR(200)     NOT NULL,
        CONSTRAINT UQ_UserExternalLogins_Issuer_Subject UNIQUE (Issuer, Subject)
    );

    CREATE INDEX IX_UserExternalLogins_UserId
        ON dbo.UserExternalLogins (UserId);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.tables WHERE name = 'UserRoles' AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.UserRoles
    (
        UserId      UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_UserRoles_Users REFERENCES dbo.Users (Id),
        RoleCode    NVARCHAR(50)     NOT NULL,
        CONSTRAINT PK_UserRoles PRIMARY KEY (UserId, RoleCode)
    );
END
GO
