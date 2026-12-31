# WorldPatch Delivery Plan and Backlog (Draft v1.0)

## Working assumptions
Solo part-time developer; initial Belgrade public-space pilot; web-first, Android later. Estimate 12-16 weeks for a focused beta, not a commitment. Sequence features to deliver vertical slices, not only infrastructure.

## Milestones
| ID | Estimate | Outcome | Exit criteria |
|---|---|---|---|
| M1 | 2-3 weeks | Foundation + sign-in | Local app runs, Dapper SQL connection, migrations, Google/Microsoft sign-in, public/protected endpoint tests |
| M2 | 2-3 weeks | Report creation | Authenticated user creates pending issue, chooses location, uploads validated images |
| M3 | 2 weeks | Public discovery | Anonymous map and detail pages; bounded geospatial filters; no unpublished data leaks |
| M4 | 2 weeks | Community | One vote/user, comments, follows, ownership rules |
| M5 | 2-3 weeks | Moderation | Queue, approve/reject/hide, audit log, abuse reports |
| M6 | 2-3 weeks | Beta readiness | Security/accessibility checks, monitoring, backup/restore test, IIS deployment, pilot feedback |

## Ordered implementation backlog
### M1 Foundation
- [x] Create solution and projects with dependency rules; configure DI, options, environment settings.
- [x] Create SQL Server database and versioned migrations; seed categories.
- [x] Add Dapper connection factory, repository interface and `GET /api/v1/categories`.
- [x] Add ProblemDetails, logging, health check, OpenAPI in development and API integration tests.
- [x] Select OIDC identity broker; configure Google and Microsoft; create local user on first sign-in.
- [x] Implement authentication policies and verify anonymous GET vs authenticated POST.

### M1 implementation notes (for continuing in a new session)
- Identity model: `Users`, `UserExternalLogins` (Issuer/Subject unique), `UserRoles` added in `database/migrations/0003_CreateUsers.sql`. No passwords stored; OIDC only.
- Domain: `src/WorldPatch.Domain/Entities/User.cs` adds `User` and `UserExternalLogin`.
- Application: `src/WorldPatch.Application/Users/` has `UserDto`, `IUserRepository`, and `IUserSignInService`/`UserSignInService` (find-or-create local user on first external sign-in).
- Infrastructure: `src/WorldPatch.Infrastructure/Users/UserRepository.cs` is a Dapper repository; user creation + external login insert run in one explicit SQL transaction.
- Host (`src/WorldPatch.Host/Program.cs`):
  - Cookie authentication (`CookieAuthenticationDefaults`) is the primary scheme; HttpOnly, SameSite=Lax, Secure cookie.
  - Google (`Microsoft.AspNetCore.Authentication.Google` 8.0.12) and Microsoft (`Microsoft.AspNetCore.Authentication.MicrosoftAccount` 8.0.12) are registered **only when** `Authentication:Google:ClientId/ClientSecret` and `Authentication:Microsoft:ClientId/ClientSecret` are configured (via User Secrets) — this lets the app and tests run with zero OIDC setup.
  - `OnCreatingTicket` for each external provider calls `IUserSignInService.FindOrCreateUserAsync` and attaches a `worldpatch:user_id` claim used by the rest of the app.
  - `OnRedirectToLogin`/`OnRedirectToAccessDenied` return 401/403 for any `/api/*` path instead of redirecting to a login page, so JSON API clients get correct status codes.
  - `appsettings.json` has empty `Authentication:Google`/`Authentication:Microsoft` placeholders; real `ClientId`/`ClientSecret` must be set via `dotnet user-secrets set` (never committed).
- New endpoint: `GET /api/v1/account/me` (`[Authorize]`) returns the current `worldpatch:user_id` claim; exists to validate the auth policy wiring before M2 issue endpoints are built. Not a product feature.
- Tests added:
  - `tests/WorldPatch.IntegrationTests/Account/AccountEndpointTests.cs` — anonymous `GET /api/v1/account/me` returns 401.
  - Existing `CategoriesEndpointTests` continue to pass (anonymous GET /api/v1/categories still works, confirming public endpoints are unaffected by the new auth setup).
- **Still open / not yet done for M1**: actually registering real Google/Microsoft OAuth app credentials (requires external console setup + User Secrets by a human), and a `POST` endpoint that requires authentication (explicitly listed in the milestone exit criteria as "authenticated POST" — the `/account/me` GET endpoint demonstrates the policy, but no POST exists yet; the first real POST will arrive with M2 issue creation).
- To obtain real credentials later: register OAuth apps in Google Cloud Console and Microsoft Entra ID (Azure AD) app registrations, then run:
  ```
  dotnet user-secrets set "Authentication:Google:ClientId" "<id>" --project src/WorldPatch.Host/WorldPatch.Host.csproj
  dotnet user-secrets set "Authentication:Google:ClientSecret" "<secret>" --project src/WorldPatch.Host/WorldPatch.Host.csproj
  dotnet user-secrets set "Authentication:Microsoft:ClientId" "<id>" --project src/WorldPatch.Host/WorldPatch.Host.csproj
  dotnet user-secrets set "Authentication:Microsoft:ClientSecret" "<secret>" --project src/WorldPatch.Host/WorldPatch.Host.csproj
  ```

### M2 Reporting
- [x] Implement issue schema, category FK, spatial location, status fields, history and indexes. (Done: schema, FK, split PublicationStatus/ResolutionStatus, StatusType/OldValue/NewValue/Reason history, indexes, `geography` location + spatial index, `rowversion`.)
- [x] Implement create/report validation and owner-only draft/pending edit rules.
- [ ] Implement map pin and opt-in geolocation UI.
- [x] Add image upload limits, MIME/content verification, EXIF stripping and storage abstraction.
- [x] Add nearby duplicate suggestions (nonblocking).

### M2 implementation notes
- Migrations: `0004_CreateIssues.sql`, `0005_CreateIssueImages.sql`, `0006_SplitIssueStatus.sql` (replaces single `Status` with `PublicationStatus` + `ResolutionStatus` per WP-014; backfills existing rows; history reshaped to `StatusType/OldValue/NewValue/Reason`), `0007_AddIssueLocationAndRowVersion.sql` (adds `Location geography` with SRID 4326 backfill + spatial index and `RowVersion rowversion`).
- Constants: `IssuePublicationStatus` (PendingReview/Published/Rejected/Hidden) and `IssueResolutionStatus` (Open/Acknowledged/InProgress/Resolved/Reopened). Editing and image upload allowed only while `PendingReview`.
- Endpoints: `POST /api/v1/issues`, `PUT /api/v1/issues/{id}`, `POST|GET /api/v1/issues/{id}/images`.
- Suggestions endpoint: `GET /api/v1/issues/nearby-suggestions?latitude={lat}&longitude={lng}&radiusMeters=250&maxResults=5` returns nearby `Published` issues ordered by distance; intended as nonblocking duplicate guidance during reporting.
- Known gaps: `GET /{id}/images` and static image files lack owner/published visibility checks; no rate limiting or antiforgery yet.

### M3 Discovery
- [ ] Implement paginated bounding-box query and category/status filters.
- [ ] Implement MapLibre map markers and accessible list alternative.
- [ ] Implement issue detail page and status history.
- [ ] Verify unpublished issue IDs never resolve publicly.

### M4 Community
- [x] Add vote insert/delete with unique constraint and idempotency.
- [ ] Add moderated comments and follow/unfollow.
- [ ] Add abuse reporting, rate limits and ownership tests.

### M5 Moderation
- [~] Add moderator review queue, approve/reject/hide actions. (Done: API queue + approve/reject/hide endpoints with role gating and persistence. Open: moderator UI.)
- [~] Add state transition validation, audit and evidence handling. (Done: transition precondition validation + immutable ModerationActions and IssueStatusHistory writes. Open: evidence attachment.)
- [ ] Add admin category management and basic user moderation.

### M6 Beta
- [ ] Threat model, security review, accessibility checks, load smoke tests.
- [ ] Test SQL backup and restore; configure logs, metrics and alerts.
- [ ] Configure IIS HTTPS deployment, secrets, CI/CD and migrations.
- [ ] Recruit pilot testers, track report-to-resolution metrics and feedback.

## Initial validation metrics (targets, not forecasts)
500 registered users, 100 published reports, 150 monthly active users, 30% of reports with community engagement, 10 verified resolutions, 2 participating organizations. Prioritize verified real-world outcomes over raw registrations.

## Risks and mitigations
- Cold start: seed with verified community partners; launch in one neighborhood/city.
- Spam/abuse: moderator approval, rate limits, image checks, reporting.
- Privacy/safety: coarse public location where necessary; no private profile data in API.
- Government adoption: avoid depending on municipal procurement for MVP success.
- Scope creep: defer AI, payments, marketplace, Android and organization dashboard.

## Immediate next sprint (one vertical slice)
1. Create repo, solution and CI build.
2. Add first migration (`Categories`) and Dapper repository.
3. Implement public `GET /api/v1/categories` with tests.
4. Build a Razor page that fetches categories using jQuery.
5. Demo end-to-end locally before adding authentication and issues.

## Pending confirmations
Moderation auto-publish vs manual beta, location policy, storage provider, identity broker, exact issue editing/resolution authority, production hosting topology, and final legal/privacy review.
