# WorldPatch Screen-by-Screen UX Flows v1.1

Companion to `WorldPatch-User-Flows-v1.0.md`. Proposed screens, not implemented features. **MVP** means initial reporting release; **P2** means WorldPatch Projects and organizations; **P3** means commercial extensions.

## Shared UX rules
- Responsive ASP.NET Core MVC/Razor + Bootstrap + jQuery, consuming the versioned REST API.
- Public browsing needs no sign-in; write actions require authentication. Return users to the intended screen after sign-in.
- Every view supports loading, empty, error, and permission-denied states. Forms preserve entered data on validation failures.
- Map screens must have an accessible list alternative. Never expose pending/hidden reports in public search or details.
- Distinguish project completion from verified issue resolution. Project approval does not grant permission for physical work.

## Screen inventory
| ID | Screen | Access | Release |
|---|---|---|---|
| UX-001 | Home | Public | MVP |
| UX-002 | Explore Map and List | Public | MVP |
| UX-003 | Issue Detail | Public if published | MVP |
| UX-004 | Sign In | Public | MVP |
| UX-005 | First Login Onboarding | Signed in | MVP |
| UX-006 | My Dashboard | Signed in | MVP |
| UX-007 | Report: Select Location | Signed in | MVP |
| UX-008 | Report: Details and Photos | Signed in | MVP |
| UX-009 | Report: Review | Signed in | MVP |
| UX-010 | Submission Confirmation | Reporter | MVP |
| UX-011 | My Reports / Owner Detail | Reporter | MVP |
| UX-012 | Moderation Queue | Moderator | MVP |
| UX-013 | Moderation Review | Moderator | MVP |
| UX-014 | Admin Console | Administrator | MVP |
| UX-015 | Projects Directory / Detail | Public | P2 |
| UX-016 | Project Proposal | Signed in | P2 |
| UX-017 | Coordinator Workspace | Coordinator | P2 |
| UX-018 | Volunteer Application | Signed in | P2 |
| UX-019 | Organization Verification | Representative | P2 |
| UX-020 | Organization Workspace | Verified representative | P2 |
| UX-021 | Provider Verification / Offers | Provider | P3 |
| UX-022 | Sponsor Opportunities | Sponsor | P3 |
| UX-023 | Evidence / Resolution Review | Authorized actor | P2 |
| UX-024 | Notifications / Preferences | Signed in | MVP basic; P2 expanded |

## Visitor flow
### UX-001 Home
**Entry:** Direct URL, campaign link, search. **Elements:** Mission, how it works, Explore Map CTA, Report CTA, sign-in link. **Primary action:** Explore Map -> UX-002. **Alternate:** Report -> UX-004 if anonymous. **Acceptance:** Anonymous visitor can discover issues without an account.

### UX-002 Explore Map and List
**Entry:** Home/navigation. **Elements:** Map, synchronized list, search, category and status filters, visible geographic bounds. **Action:** Pan/search/filter -> bounded public API query; select result -> UX-003. **Exceptions:** GPS denied -> manual search; no results -> empty state; API failure -> retry. **Acceptance:** Only published issues; keyboard/list alternative; bounded pagination.

### UX-003 Issue Detail
**Entry:** Marker, list, shared link. **Elements:** Title, category, public-safe location, approved photos/comments, status history, vote/follow actions, related projects when enabled. **Action:** Vote/follow/comment -> sign-in if necessary; related project -> UX-015. **Exceptions:** Hidden/pending/unknown ID -> safe 404. **Acceptance:** No private user information or moderation notes exposed.

## Registered user flow
### UX-004 Sign In
**Entry:** Sign In or protected CTA. **Elements:** Continue with Google/Microsoft, terms/privacy links. **Action:** OIDC redirect and validated callback -> UX-005 on first login, otherwise original destination. **Exceptions:** Cancelled/failed provider login, disabled account, expired session. **Acceptance:** No passwords or tokens displayed; safe return URLs only.

### UX-005 First Login Onboarding
**Entry:** First successful OIDC callback. **Elements:** Display name, optional city, applicable terms acknowledgment, optional communication consent. **Action:** Save profile -> original destination. **Exceptions:** Save failure, required consent missing. **Acceptance:** Issuer/subject uniquely identify local account; marketing consent is separate.

### UX-006 My Dashboard
**Entry:** Profile menu. **Elements:** My Reports, Following, Comments, Notifications, My Projects when enabled. **Action:** New Report -> UX-007; report -> UX-011; notification -> UX-024. **Empty state:** First-report CTA. **Acceptance:** Data scoped to current user.

## Reporter flow
### UX-007 Location and Duplicate Check
**Entry:** Report CTA. **Elements:** Map pin, location search, opt-in GPS, nearby reports. **Action:** Choose existing issue -> UX-003, or Continue -> UX-008. **Exceptions:** GPS denied, no nearby reports, invalid coordinates. **Acceptance:** Manual location always possible; no automatic merge without explicit rule.

### UX-008 Details and Photos
**Entry:** Valid location. **Elements:** Category, title, description, optional image preview/remove, location summary. **Action:** Validate -> UX-009; Back -> UX-007 preserving data. **Exceptions:** Invalid fields, unsupported/oversize image, failed upload. **Acceptance:** Server validates uploads and strips EXIF before publication.

### UX-009 Review and Submit
**Entry:** Valid report. **Elements:** Read-only summary and moderation notice. **Action:** Edit previous steps or Submit -> API creates PendingReview -> UX-010. **Exceptions:** Session expiry, duplicate click, network failure. **Acceptance:** No duplicate accidental submission; clear issue reference.

### UX-010 Confirmation
**Entry:** Successful create. **Elements:** Report ID, PendingReview status, next steps. **Action:** View My Report -> UX-011. **Acceptance:** Never imply pending report is public.

### UX-011 My Reports / Owner Detail
**Entry:** Dashboard/confirmation. **Elements:** Owner reports including pending/rejected, moderation reasons where permitted, status history. **Action:** Edit permitted fields, add evidence, request reopening. **Exceptions:** Locked report, conflict, hidden/rejected state. **Acceptance:** Ownership enforced server-side and changes audited.

### UX-024 Notifications
**Entry:** Header/dashboard. **Elements:** Moderation and status updates, followed issue events, preferences. **Action:** Open linked record; mark read; change preferences. **Exceptions:** Empty inbox or delivery error. **Acceptance:** No private data in unauthorized notifications.

## Moderator and administrator flow
### UX-012 Moderation Queue
**Entry:** Moderator menu. **Elements:** Pending reports, flags, filters, age, reviewer assignment if used. **Action:** Open item -> UX-013. **Exceptions:** Empty queue, item reviewed concurrently. **Acceptance:** Policy-protected and paginated.

### UX-013 Moderation Review
**Entry:** Queue item. **Elements:** Report content, photos, map, duplicate suggestions, history, reason field. **Action:** Approve, reject with reason, hide published content; request changes/mark duplicate only after states defined. **Exceptions:** Conflict, invalid transition, escalation. **Acceptance:** Actor, reason and decision recorded; public visibility updates atomically.

### UX-014 Admin Console
**Entry:** Admin menu. **Elements:** Users, roles, categories, audit logs, settings; organizations/projects when enabled. **Action:** Manage with confirmation. **Exceptions:** Stale role, save failure, last-admin removal attempt. **Acceptance:** Server-side admin policy and immutable audit evidence.

## WorldPatch Projects flow (P2)
### UX-015 Projects Directory / Detail
**Entry:** Projects menu or linked issue. **Elements:** Approved projects, linked issues, coordinator, status, milestones, permissions and updates. **Action:** Propose -> UX-016; Volunteer -> UX-018. **Exceptions:** No projects, blocked/cancelled project. **Acceptance:** Approval never implies authorization for physical work.

### UX-016 Project Proposal
**Entry:** Published issue -> Propose Solution. **Elements:** Title, proposed solution, benefit, resources, risks, permissions. **Action:** Save draft; submit for review; track decision. **Exceptions:** Similar proposal, missing safety information, changes requested. **Acceptance:** Unapproved proposal cannot solicit unauthorized action.

### UX-017 Coordinator Workspace
**Entry:** Coordinator opens assigned project. **Elements:** Milestones, tasks, participants, resources, permissions, updates, evidence. **Action:** Plan, invite, approve volunteer, assign authorized task, submit evidence -> UX-023. **Exceptions:** Permission pending, blocked task, coordinator replaced. **Acceptance:** Task execution gated by required authorization and scope.

### UX-018 Volunteer Opportunities
**Entry:** Project detail. **Elements:** Role, schedule, skill requirements, safety information, coordinator. **Action:** Apply/withdraw; see decision and assigned tasks. **Exceptions:** Full capacity, ineligible, declined, cancelled. **Acceptance:** Opt-in participation does not grant unrestricted edit rights.

### UX-019 Organization Onboarding
**Entry:** Partnership CTA. **Elements:** Organization identity, representative, verification documents, requested service area. **Action:** Submit for verification. **Exceptions:** Duplicate organization, insufficient evidence, rejection. **Acceptance:** No organizational authority until verified.

### UX-020 Organization Workspace
**Entry:** Verified representative dashboard. **Elements:** Scoped issues, invitations, team, assignments, official updates. **Action:** Acknowledge/assign/update, accept invitation, submit evidence -> UX-023. **Exceptions:** Revoked access, outside-scope issue, assignment conflict. **Acceptance:** All actions limited to verified organization scope.

### UX-023 Evidence and Resolution Review
**Entry:** Completion claim. **Elements:** Linked issue/project, evidence, claimed outcome, reviewer decisions, audit trail. **Action:** Submit evidence, approve/reject/request more, request reopening. **Exceptions:** Incomplete/disputed evidence. **Acceptance:** Project completion never automatically closes every linked issue; independent verification required.

## Commercial flow (P3)
### UX-021 Provider Verification and Offers
**Entry:** Provider onboarding/project opportunity. **Elements:** Credentials, verification, eligible work, offer details. **Action:** Request verification; submit/withdraw offer; evidence on completion. **Exceptions:** Unverified or expired credentials. **Acceptance:** Do not imply licenses/insurance without verification; contracts remain necessary.

### UX-022 Sponsor Opportunities
**Entry:** Eligible project. **Elements:** Purpose, responsible owner, funding/resource needs, sponsorship terms. **Action:** Propose support, track review. **Exceptions:** Ineligible project, declined proposal, compliance pending. **Acceptance:** No payment flow before legal, financial and fraud controls exist.

## End-to-end paths
| Scenario | Screen sequence | Result |
|---|---|---|
| Browse anonymously | UX-001 -> UX-002 -> UX-003 | Public issue visible |
| Sign in to vote | UX-003 -> UX-004 -> UX-005 if new -> UX-003 | Return to issue |
| Submit report | UX-007 -> UX-008 -> UX-009 -> UX-010 -> UX-011 | Pending report |
| Approve report | UX-012 -> UX-013 -> UX-002/003 | Public report |
| Propose project | UX-003 -> UX-016 -> review -> UX-015 | Approved project |
| Volunteer | UX-015 -> UX-018 -> coordinator review | Authorized participation |
| Organization responds | UX-019 -> verification -> UX-020 -> UX-023 | Auditable update |

## Copilot implementation checklist
- [ ] Build MVP screens before P2/P3 modules.
- [ ] Use versioned JSON API; no direct browser-to-database calls.
- [ ] Validate and authorize every state-changing action server-side.
- [ ] Preserve forms and safe return destinations across errors/sign-in.
- [ ] Provide accessible labels, focus states, status announcements, map list alternative.
- [ ] Test unpublished report leakage, ownership, duplicate submissions, moderation conflicts and permission boundaries.
- [ ] Gate future navigation and API capabilities behind explicit feature and authorization policies.

**Suggested order:** UX-001, UX-002, UX-003, UX-004/005, UX-007 to UX-011, UX-012/013, UX-006/014/024, then P2 and P3.
