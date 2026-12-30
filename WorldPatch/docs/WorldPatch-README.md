# WorldPatch: project handoff

Status: Draft v1.0. This is a planning baseline for implementation with GitHub Copilot, not a completed implementation.

## Product
WorldPatch is a public, community-driven platform to report problems in physical public spaces, discover nearby reports, collaborate, and track verifiable resolution. Start with a Belgrade pilot, design for internationalization and later Android clients.

## Confirmed choices
- ASP.NET Core, C#, REST/JSON API-first modular monolith.
- ASP.NET Core MVC/Razor + jQuery and Bootstrap for the responsive web client; no React.
- SQL Server and Dapper for application data; SQL authentication for the application's DB connection.
- OpenID Connect/social sign-in (Google and Microsoft initially); external identity is distinct from DB authentication.
- Anonymous users can browse published reports and maps; authentication is required for submissions, voting, comments, following and changes.
- IIS initial hosting; Android app later, consuming the same API.

## Provisional choices (confirm during implementation)
- Public-space reports only in MVP; private organization workflows later.
- Manual moderator approval during beta; eventually risk-based auto-publication.
- GPS (with consent) plus manual map location selection.
- MapLibre GL JS; SQL Server `geography`; Bootstrap 5.
- One ASP.NET Core host for MVC and API controllers initially, with separate Application/Domain/Infrastructure libraries.
- Identity provider/vendor, image storage provider, retention rules, exact UX and legal requirements remain open.

## Documents
1. [Product specification](WorldPatch-Spec.md)
2. [Architecture and data model](WorldPatch-Architecture.md)
3. [Delivery plan and backlog](WorldPatch-Plan.md)
4. [Copilot implementation instructions](WorldPatch-Copilot-Instructions.md)

## First step
Create the solution skeleton and a single public `GET /api/v1/categories` endpoint backed by Dapper, with automated tests. Do not implement the whole backlog in one prompt.

## Local development setup (M1 vertical slice)
Prerequisites: .NET 8 SDK, SQL Server (LocalDB, Express, or a full instance).

1. Create the local database once (adjust `-S` for your instance, e.g. `(localdb)\MSSQLLocalDB`):
   `sqlcmd -S "<your-instance>" -Q "IF DB_ID('WorldPatch') IS NULL CREATE DATABASE WorldPatch;"`
2. Create a dedicated least-privilege SQL login for the app (do not use `sa`):
   ```
   sqlcmd -S "<your-instance>" -Q "CREATE LOGIN worldpatch_app WITH PASSWORD = '<choose-a-strong-password>', CHECK_POLICY = ON;"
   sqlcmd -S "<your-instance>" -d WorldPatch -Q "CREATE USER worldpatch_app FOR LOGIN worldpatch_app;"
   sqlcmd -S "<your-instance>" -d WorldPatch -Q "ALTER ROLE db_datareader ADD MEMBER worldpatch_app; ALTER ROLE db_datawriter ADD MEMBER worldpatch_app; ALTER ROLE db_ddladmin ADD MEMBER worldpatch_app;"
   ```
   `db_ddladmin` is required because DbUp executes schema-creating migration scripts under this login; it is still far narrower than `sysadmin`/`sa`.
3. Store the real connection string in **.NET User Secrets**, never in `appsettings*.json` (those files are committed to source control):
   ```
   dotnet user-secrets init --project src/WorldPatch.Host/WorldPatch.Host.csproj
   dotnet user-secrets set "ConnectionStrings:WorldPatch" "Data Source=<your-instance>;Database=WorldPatch;User ID=worldpatch_app;Password=<your-password>;Encrypt=False;TrustServerCertificate=False;" --project src/WorldPatch.Host/WorldPatch.Host.csproj
   ```
   `appsettings.Development.json` only holds a safe LocalDB placeholder; User Secrets override it automatically when `ASPNETCORE_ENVIRONMENT=Development`.
4. Run the host: `dotnet run --project src/WorldPatch.Host/WorldPatch.Host.csproj`. On startup it applies versioned SQL scripts from `database/migrations` via DbUp (embedded in the Infrastructure assembly) and seeds categories.
5. Verify: `GET http://localhost:<port>/api/v1/categories` returns the seeded category list; `GET /health` returns `Healthy`.
6. Run tests: `dotnet test WorldPatch.sln`. Integration tests set `SkipDatabaseMigration=true` and substitute an in-memory fake repository, so they do not require a live database.
### Running the host locally for manual testing (not `dotnet test`)
`appsettings.Development.json` uses `Trusted_Connection=True` (Windows auth) against `(localdb)\MSSQLLocalDB` by default, so no SQL login setup (steps 2-3) is strictly required just to click around manually, as long as `ASPNETCORE_ENVIRONMENT=Development` is set. The default `dotnet run` launch profile sets this automatically, but if you run with `--no-launch-profile` (e.g. to pick a custom `--urls`) you must set it explicitly, or the app falls back to `appsettings.json` (SQL login `worldpatch_app`), which fails unless that login/password was created and matches User Secrets:
7. (Optional, required only for real Google/Microsoft sign-in) Register OAuth apps in Google Cloud Console and Microsoft Entra ID, then store credentials in User Secrets � never in `appsettings*.json`:
   ```
   dotnet user-secrets set "Authentication:Google:ClientId" "<id>" --project src/WorldPatch.Host/WorldPatch.Host.csproj
   dotnet user-secrets set "Authentication:Google:ClientSecret" "<secret>" --project src/WorldPatch.Host/WorldPatch.Host.csproj
   dotnet user-secrets set "Authentication:Microsoft:ClientId" "<id>" --project src/WorldPatch.Host/WorldPatch.Host.csproj
   dotnet user-secrets set "Authentication:Microsoft:ClientSecret" "<secret>" --project src/WorldPatch.Host/WorldPatch.Host.csproj
   ```
   Without these, the app and tests still run normally; the Google/Microsoft authentication handlers are only registered when both ClientId and ClientSecret are present. `GET /api/v1/account/me` (`[Authorize]`) is available to verify the cookie authentication policy end-to-end once a provider is configured and a sign-in flow is added.

Notes:
- `Microsoft.Data.SqlClient` is pinned to `6.1.4` in `WorldPatch.Infrastructure.csproj` to match the version required by `dbup-sqlserver`; do not downgrade without re-verifying migrations run successfully.
- DbUp does not create the target database automatically; the `WorldPatch` database must exist before migrations run (see step 1).
- Never commit real credentials (including `sa`) to `appsettings*.json`; `.gitignore` excludes `secrets.json` as a backstop, but User Secrets (step 3) is the primary mechanism.
