# WorldPatch Technical Architecture (Draft v1.0)

## System design
One deployable ASP.NET Core host serves Razor MVC views and `/api/v1/*` JSON endpoints. jQuery calls same-origin API. The future Android client uses the same versioned API. Application services contain business rules; controllers remain thin. Infrastructure implements Dapper repositories and integrations; Domain holds entities and invariants.

```text
WorldPatch.sln
  src/WorldPatch.Host/             # MVC, Razor, API controllers, wwwroot, composition root
  src/WorldPatch.Application/      # use cases, DTOs, interfaces, validation
  src/WorldPatch.Domain/           # entities, enums, rules
  src/WorldPatch.Infrastructure/   # Dapper, SQL scripts, identity adapters, image storage
  tests/WorldPatch.UnitTests/
  tests/WorldPatch.IntegrationTests/
  database/migrations/
```

Dependencies: Host -> Application + Infrastructure (DI composition); Infrastructure -> Application + Domain; Application -> Domain; Domain -> none. Avoid direct controller SQL and leaking DB models into API contracts.

## Identity and authorization
SQL authentication is only for the backend's SQL Server connection. Users sign in through an OIDC-capable identity broker/provider supporting Google and Microsoft. Store local profile and provider issuer/subject mappings, not passwords. Browser: secure HttpOnly SameSite cookie and CSRF protection on state-changing calls. Android later: OAuth 2.0 Authorization Code + PKCE and API-issued/audience-valid access tokens. Do not treat an arbitrary Google ID token as an API access token. Public read endpoints allow anonymous access; writes require authentication and ownership/policy checks. Choose/configure provider and token validation before implementation.

## Initial relational schema (design, not executable DDL)
| Table | Key columns / constraints |
|---|---|
| Users | Id uniqueidentifier PK, DisplayName, CreatedAtUtc, IsActive |
| UserExternalLogins | UserId FK, Issuer, Subject; UNIQUE(Issuer, Subject) |
| UserRoles | UserId FK, RoleCode; UNIQUE(UserId, RoleCode) |
| Categories | Id PK, Slug UNIQUE, Name, IsActive, SortOrder |
| Issues | Id PK, CreatedByUserId FK, CategoryId FK, Title nvarchar(200), Description nvarchar(max), Location geography, PublicationStatus, ResolutionStatus, CreatedAtUtc, UpdatedAtUtc, RowVersion rowversion |
| IssueImages | Id PK, IssueId FK, StorageKey, ContentType, CreatedAtUtc |
| IssueVotes | IssueId FK, UserId FK; UNIQUE(IssueId, UserId) |
| IssueComments | Id PK, IssueId FK, UserId FK, Body, CreatedAtUtc, ModerationStatus |
| IssueFollowers | IssueId FK, UserId FK; UNIQUE(IssueId, UserId) |
| IssueStatusHistory | Id PK, IssueId FK, ChangedByUserId FK, StatusType, OldValue, NewValue, Reason, CreatedAtUtc |
| IssueFlags | Id PK, IssueId FK, ReporterUserId FK, Reason, CreatedAtUtc, ReviewStatus |
| ModerationActions | Id PK, IssueId FK, ModeratorUserId FK, Action, Reason, CreatedAtUtc |
| AuditLogs | Id PK, ActorUserId nullable, Action, TargetType, TargetId, CreatedAtUtc, Metadata |

SQL Server `geography` with SRID 4326 and spatial index for map/nearby queries. Check latitude [-90,90], longitude [-180,180]; validate bounds at API and database boundary. Index `Issues(PublicationStatus, CategoryId, CreatedAtUtc)` as a starting point and tune using actual query plans. Consider filtered indexes as workload becomes known. Store images in object storage, not DB binary columns. Never expose raw storage keys or private image locations.

## API contract baseline
All JSON endpoints prefixed `/api/v1`. Use consistent `ProblemDetails` errors, validation errors, request IDs and pagination. Cap page size and geographic radius; never return unbounded issues.

| Method | Route | Access | Purpose |
|---|---|---|---|
| GET | /issues | Public | Published issues; bbox, category, status, cursor/page |
| GET | /issues/{id} | Public | Published issue details |
| GET | /categories | Public | Active categories |
| POST | /issues | User | Submit pending issue |
| PATCH | /issues/{id} | Owner/policy | Update permitted fields |
| POST | /issues/{id}/images | Owner/policy | Upload validated photo |
| POST | /issues/{id}/votes | User | Vote idempotently |
| DELETE | /issues/{id}/votes | User | Remove own vote |
| GET | /issues/{id}/comments | Public | Approved comments |
| POST | /issues/{id}/comments | User | Add comment |
| POST | /issues/{id}/followers | User | Follow |
| DELETE | /issues/{id}/followers | User | Unfollow |
| POST | /issues/{id}/flags | User | Flag content |
| GET | /moderation/issues | Moderator | Pending queue |
| POST | /moderation/issues/{id}/approve | Moderator | Publish |
| POST | /moderation/issues/{id}/reject | Moderator | Reject with reason |
| POST | /moderation/issues/{id}/hide | Moderator | Hide with reason |

Examples (illustrative, not final contract):
```json
{"title":"Broken sidewalk","description":"Large hole near crossing","categoryId":"<guid>","latitude":44.8,"longitude":20.46}
```
Create returns 201 with issue ID and `PendingReview`; public GET returns 404 for unpublished IDs. Use concurrency control (`rowversion`) for conflicting updates.

## Data access and migrations
Dapper with parameterized SQL, async methods, cancellation tokens, short-lived SQL connections and explicit transactions for multi-table writes. Use a versioned SQL migration runner such as DbUp or FluentMigrator; choose one. Separate SQL scripts by feature. SQL login should have least privileges; secrets via protected environment/config, never source control. Keep SQL Server for production unless an actual reason emerges to migrate.

## Testing
Unit test validation and state transitions. Integration test SQL Server repository queries, uniqueness, spatial searches, migrations and authorization. Test that public endpoints cannot leak pending issues. Add security tests for CSRF, IDOR, uploads, rate limits and token audience/issuer validation. CI builds, tests and runs static checks before IIS deployment.
