# WorldPatch Product Requirements (Draft v1.0)

## Purpose and scope
Turn reports of public-space problems into transparent, trackable progress. MVP: public-space infrastructure, waste, lighting, sidewalks, accessibility, parks, transit infrastructure, safety concerns. Avoid emergency response claims; display guidance for urgent dangers.

## Actors and permissions
| Capability | Visitor | User | Moderator | Admin |
|---|---|---|---|---|
| Browse/search published reports | Yes | Yes | Yes | Yes |
| Create report, add images | No | Yes | Yes | Yes |
| Vote, comment, follow, flag | No | Yes | Yes | Yes |
| Edit own pending report | No | Yes | Yes | Yes |
| Approve/reject/hide content | No | No | Yes | Yes |
| Manage roles/categories | No | No | No | Yes |

API authorization is mandatory, including resource ownership checks. Public responses must never expose unpublished content or private user data.

## Functional requirements
| ID | Requirement | MVP |
|---|---|---|
| WP-001 | Public map of published issues | Yes |
| WP-002 | Search by viewport/location with bounded pagination | Yes |
| WP-003 | Filter by category and status | Yes |
| WP-004 | Public issue details and status history | Yes |
| WP-005 | Google sign-in | Yes |
| WP-006 | Microsoft sign-in | Yes |
| WP-007 | Create issue with title, description and category | Yes |
| WP-008 | Select location manually or by permission-based GPS | Yes |
| WP-009 | Upload and manage issue images | Yes |
| WP-010 | Suggest nearby possible duplicates | Should |
| WP-011 | One vote per user per issue | Yes |
| WP-012 | Comment on published issues | Yes |
| WP-013 | Follow/unfollow issues | Should |
| WP-014 | Track publication and resolution states separately | Yes |
| WP-015 | Flag inappropriate content | Yes |
| WP-016 | Moderator queue and audit trail | Yes |
| WP-017 | Admin manage categories | Yes |
| WP-018 | User profile/preferences | Should |
| WP-019 | Notifications | Later |
| WP-020 | Organization dashboard and commercial features | Later |

## Reporting workflow
1. Visitor browses published issues; sign-in required to submit.
2. User chooses map pin or consents to GPS, enters category/title/description and optional photos.
3. API validates input, limits abuse, strips image EXIF and checks nearby possible duplicates.
4. New report enters `PendingReview`; only owner and moderators can see it.
5. Moderator approves to `Published`, rejects with reason, or hides later if needed.
6. Community votes/comments/follows; status updates require appropriate authorization and evidence.
7. Verified resolution is recorded with actor, timestamp and supporting evidence; issues may reopen.

## State model
Publication: `Draft` (optional client-side), `PendingReview`, `Published`, `Rejected`, `Hidden`.
Resolution: `Open`, `Acknowledged`, `InProgress`, `Resolved`, `Reopened`.
Do not infer resolution from votes. Keep a history of every status transition and moderator action. Only published issues are publicly readable.

## Acceptance criteria examples
- Anonymous `GET /api/v1/issues` returns only published items and does not expose creator email or external identity IDs.
- Anonymous `POST /api/v1/issues` is rejected with 401; authenticated requests without permission receive 403.
- Invalid coordinates or oversized uploads receive a validation response without database changes.
- User cannot edit another user's report or vote twice on the same issue.
- A report pending review is absent from public map results even if its ID is known.
- Moderation transitions create an immutable audit record.
- Location permission denial still allows manual map selection.

## Nonfunctional requirements
- HTTPS; rate limiting, input validation, CSRF defense for cookie-authenticated writes, secure headers, output encoding and upload scanning/validation.
- Accessibility: target WCAG 2.2 AA for key workflows, keyboard map alternatives and readable forms.
- Privacy: minimize personal data, remove image metadata, support account deletion/retention policies and avoid revealing sensitive precise locations.
- Operational: structured logs without secrets, health checks, backups/restore testing, environment-specific configuration and migration rollback strategy.
- Performance: paginated/bounded map queries; measure API p95 latency and SQL execution plans before setting production SLOs.
- Internationalization-ready labels, timestamps stored UTC, local display time.

## Explicitly out of MVP
Payments, contractor marketplace, crowdfunding, organizational SLAs, AI moderation, native Android app, microservices and complex notifications.

## Open product decisions
Confirm beta moderation policy, GPS/manual location behavior, image limits, categories, permitted edits, who can mark resolution, moderation appeal policy, privacy/legal requirements, and launch metrics.
