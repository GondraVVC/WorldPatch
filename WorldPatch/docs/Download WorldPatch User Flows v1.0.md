# WorldPatch User Flows Specification v1.0

For WorldPatch, I recommend designing user flows around **two connected workflows**:

1. **Issue Management:** Discover, report, validate, and track problems.
2. **WorldPatch Projects:** Propose solutions, organize participants, coordinate work, and verify improvements.

Because we've expanded the concept beyond reporting, we should also expand our original four user roles.

## 1. User roles overview

I recommend distinguishing platform permissions from participation roles. A registered user might be both an issue reporter and a project volunteer without needing separate accounts.

| Role | Main responsibility | Phase |
|---|---|---|
| Visitor | Discover public issues and projects | MVP |
| Registered User | Report issues and participate in discussions | MVP |
| Issue Reporter | Manage issues they submitted | MVP |
| Moderator | Review reports and community content | MVP |
| Administrator | Manage platform configuration and permissions | MVP |
| Project Proposer | Propose community improvement projects | Phase 2 |
| Project Coordinator | Organize approved community projects | Phase 2 |
| Volunteer | Participate in authorized projects | Phase 2 |
| Organization Representative | Manage issues and projects assigned to an organization | Phase 2 |
| Service Provider | Offer professional services | Phase 3 |
| Sponsor | Support eligible improvement projects | Phase 3 |

**Important:** Issue Reporter, Project Proposer, and Volunteer should generally be capabilities of a registered user, not permanent system-wide security roles.

---

# PART I: CORE APPLICATION FLOWS

## 2. Visitor flow

**Goal:** Discover WorldPatch and explore local problems without registering.

### Entry points
- WorldPatch homepage
- Public issue map
- Shared issue link
- Shared project link
- Search engine

### Main flow
1. Visitor opens WorldPatch.
2. Application displays the public map.
3. Visitor searches for a city or location.
4. Application displays published issues.
5. Visitor filters by category or resolution status.
6. Visitor selects an issue.
7. Application displays description, location, photographs, community engagement, resolution status, and public updates.
8. Visitor may explore related projects.
9. Visitor selects an action requiring authentication.
10. Application invites them to sign in.

### Available actions
- Browse issues.
- Search locations.
- View published issue details.
- View public projects.
- Read approved comments.
- View resolution history.

### Restricted actions
- Create reports.
- Vote.
- Comment.
- Follow issues.
- Propose projects.
- Volunteer.

**Success condition:** Visitor discovers useful information and understands how to participate.

## 3. Registered user flow

**Goal:** Participate in WorldPatch using a single account.

### Registration and authentication
1. User selects **Sign In**.
2. Application offers Google or Microsoft login.
3. User authenticates with the selected provider.
4. WorldPatch validates the authentication response.
5. Application checks whether the external identity is already linked to a local profile.
6. If not, a new local user profile is created.
7. User accepts applicable terms and privacy information.
8. User is redirected to the original page or dashboard.

### User dashboard
| Section | Purpose |
|---|---|
| My Reports | Issues submitted by the user |
| Following | Issues the user follows |
| My Comments | Discussions they participated in |
| My Projects | Projects proposed or joined |
| Notifications | Relevant updates |
| Profile | Account settings |

### Main user actions
- Report an issue.
- Vote on an existing issue.
- Add comments.
- Follow issues.
- Flag inappropriate content.
- Suggest solutions.
- Participate in projects when enabled.

**Success condition:** The user can participate without needing to understand the platform's internal roles.

## 4. Issue reporter flow

**Goal:** Make a real-world problem visible.

### Create report
1. User selects **Report a Problem**.
2. Application opens a map.
3. User chooses current GPS location (with permission) or manual map selection.
4. Application displays nearby existing issues.
5. User checks whether the problem has already been reported.

**Decision: Existing issue found?**
- **Yes:** User can open the existing report, vote, comment, or follow it.
- **No:** User continues creating a report.

6. User selects a category.
7. User enters a title.
8. User describes the problem.
9. User uploads optional photographs.
10. Application validates the submission.
11. User reviews the report.
12. User submits it.
13. Application creates the issue with publication status `PendingReview`.
14. User receives confirmation.

### After submission
- View their pending report.
- Edit permitted fields before approval.
- See moderation decisions.
- Follow publication and resolution updates.
- Submit additional evidence.
- Request reopening if the problem persists.

### Exceptional flows
| Situation | Application behavior |
|---|---|
| User denies GPS permission | Allow manual map selection |
| Duplicate issue detected | Suggest existing report |
| Image rejected | Explain file restriction |
| Report rejected | Display moderation reason |
| Report hidden | Show appropriate explanation to owner |
| Network failure | Preserve form data where feasible |

**Success condition:** A valid issue enters the moderation workflow and can become publicly visible.

## 5. Moderator flow

**Goal:** Maintain report quality, trust, and safety.

### Main flow
1. Moderator signs in.
2. Application verifies moderator permissions.
3. Moderator opens the moderation dashboard.
4. Application displays pending reports.
5. Moderator selects a report.
6. Moderator reviews title and description, category, location, photographs, potential duplicates, and moderation flags.
7. Moderator selects a decision.

### Possible decisions
| Decision | Result |
|---|---|
| Approve | Report becomes published |
| Reject | Report is rejected with a reason |
| Hide | Published content becomes unavailable publicly |
| Request changes | Reporter is asked to correct information |
| Mark duplicate | Report is linked to an existing issue |

`RequestChanges` and `Duplicate` would require additional moderation states or reason codes in our current specification.

### Additional responsibilities
- Review flagged comments.
- Investigate suspicious activity.
- Handle abuse reports.
- Review disputed resolutions.
- Escalate sensitive cases.

Every moderation decision must be recorded.

**Success condition:** Public content meets moderation requirements and decisions are auditable.

## 6. Administrator flow

**Goal:** Manage the platform securely.

### Main flow
1. Administrator signs in.
2. Application verifies administrator permissions.
3. Administrator opens the administration dashboard.
4. Administrator selects a management area.

### Management areas
| Area | Actions |
|---|---|
| Users | Activate, suspend, review accounts |
| Roles | Assign and revoke permissions |
| Categories | Create, edit, deactivate |
| Moderation | Review escalated cases |
| Organizations | Verify and manage organizations |
| Projects | Configure project policies |
| Audit Logs | Review administrative actions |
| Settings | Manage application configuration |

### Security requirements
- Administrative permissions are enforced server-side.
- Sensitive changes are logged.
- Administrators cannot silently modify audit history.
- Privileged actions require appropriate authentication safeguards.
- Organization-specific permissions remain separate from global administrator permissions.

**Success condition:** Platform configuration and privileged operations remain controlled and traceable.

---

# PART II: WORLDPATCH PROJECTS

## 7. Project proposer flow

**Goal:** Turn an existing issue into a proposed improvement project.

### Main flow
1. Registered user opens a published issue.
2. User selects **Propose a Solution**.
3. Application checks whether the issue already has related projects.
4. User enters project title, proposed solution, expected benefit, estimated resources, required permissions (if known), and potential risks.
5. User submits the proposal.
6. Proposal enters review.
7. Moderator or authorized reviewer evaluates it.
8. Proposal is approved, rejected, or returned for changes.
9. Approved proposal becomes a visible WorldPatch Project.

### Project proposal statuses
- Draft
- Submitted
- UnderReview
- Approved
- Rejected
- Cancelled

**Success condition:** A valid proposal becomes an approved project without implying permission to perform physical work.

## 8. Project coordinator flow

**Goal:** Organize and monitor an approved improvement project.

### Main flow
1. User is assigned or approved as coordinator.
2. Coordinator opens the project dashboard.
3. Coordinator defines project milestones, tasks, required skills, volunteer opportunities, resource needs, dependencies, and permissions.
4. Coordinator invites participating organizations.
5. Coordinator reviews volunteer applications.
6. Coordinator assigns approved tasks.
7. Project participants submit updates.
8. Coordinator reviews progress.
9. Coordinator submits completion evidence.
10. Project enters verification.

### Project execution statuses
| Status | Meaning |
|---|---|
| Planning | Scope and requirements being established |
| AwaitingPermissions | Required authorizations outstanding |
| Ready | Approved to begin |
| InProgress | Authorized activities underway |
| Blocked | Work cannot proceed |
| PendingVerification | Completion evidence submitted |
| Completed | Outcome verified |
| Cancelled | Project discontinued |

**Critical rule:** Project approval within WorldPatch must not be treated as legal permission to undertake repairs or access restricted property.

**Success condition:** The project is coordinated transparently and reaches a verified outcome.

## 9. Volunteer flow

**Goal:** Contribute time or skills to a community improvement project.

### Main flow
1. User opens the Projects section.
2. Application displays projects accepting volunteers.
3. User filters by location, activity type, required skills, and availability.
4. User selects a project.
5. Application displays objectives, coordinator, tasks, requirements, and safety information.
6. User selects **Apply to Volunteer**.
7. User provides relevant information.
8. Coordinator reviews the application.
9. Application notifies the user of the decision.
10. Approved volunteer receives task information.
11. Volunteer participates in authorized activities.
12. Volunteer submits progress or completion updates.

### Volunteer application statuses
- Applied
- Approved
- Rejected
- Withdrawn
- Completed

**Success condition:** The volunteer participates safely in an authorized activity.

## 10. Organization representative flow

**Goal:** Manage issues and projects relevant to an organization.

Organizations may include municipalities, universities, property managers, and community organizations.

### Organization onboarding
1. Representative creates or requests an organization profile.
2. Representative provides organization details.
3. Application requests appropriate verification evidence.
4. Platform administrator reviews the request.
5. Organization is approved.
6. Representative receives organization-specific permissions.

### Issue management
1. Representative opens the organization dashboard.
2. Application displays issues associated with the organization's verified responsibilities.
3. Representative selects an issue.
4. Representative may acknowledge it, assign it internally, add an official update, request more information, record progress, or submit resolution evidence.
5. Relevant public updates become visible to citizens.

### Project participation
1. Organization receives a project invitation.
2. Representative reviews the proposal.
3. Organization accepts, declines, or requests clarification.
4. Authorized participants coordinate responsibilities.
5. Organization contributes updates or resources.
6. Completion evidence is submitted for verification.

**Important:** A user claiming responsibility for a location does not automatically receive authority over every issue at that location.

**Success condition:** Organizations can participate without compromising the independence of community reports.

---

# PART III: FUTURE COMMERCIAL ROLES

## 11. Service provider flow

**Goal:** Offer qualified professional services for eligible projects.

### Main flow
1. Service provider registers.
2. Provider submits business and qualification details.
3. Platform verifies applicable information.
4. Provider browses eligible opportunities.
5. Provider submits an offer.
6. Project coordinator or authorized organization reviews offers.
7. A provider is selected.
8. Work proceeds under an appropriate agreement.
9. Provider submits completion evidence.
10. Authorized reviewers verify the result.

WorldPatch should not automatically represent providers as licensed or insured unless those credentials have been verified.

## 12. Sponsor flow

**Goal:** Support approved community improvement initiatives.

### Main flow
1. Sponsor creates an account or organization profile.
2. Sponsor browses eligible projects.
3. Sponsor reviews project purpose, funding requirements, responsible organization, approval status, and intended use of funds.
4. Sponsor selects a project.
5. Sponsor proposes support.
6. Project owner reviews the offer.
7. Appropriate agreements and payment arrangements are completed.
8. Sponsor receives permitted progress updates.
9. Project completion and use of resources are documented.

Financial transactions should be introduced only after payment, legal, and fraud-prevention requirements have been designed.

---

# PART IV: SHARED WORKFLOWS

## 13. Issue-to-project lifecycle

This is the most important cross-role workflow in WorldPatch.

| Step | Primary actor | Outcome |
|---|---|---|
| 1 | Reporter | Issue submitted |
| 2 | Moderator | Issue published |
| 3 | Community | Issue validated and discussed |
| 4 | Project proposer | Solution proposed |
| 5 | Reviewer | Project approved |
| 6 | Coordinator | Project planned |
| 7 | Organizations | Responsibilities and permissions confirmed |
| 8 | Volunteers/providers | Authorized activities completed |
| 9 | Coordinator | Completion evidence submitted |
| 10 | Authorized verifier | Project outcome verified |
| 11 | Community | Final outcome visible |

**An important distinction:** A completed project does not necessarily mean the original issue is resolved. For example, a community cleanup may improve a playground without fixing damaged equipment.

The issue and project lifecycles must remain independent.

## 14. Resolution verification flow

I recommend avoiding a simple button that lets anyone mark an issue resolved.

1. Authorized participant submits resolution evidence.
2. Issue enters a verification process.
3. Reviewer examines evidence.
4. Reviewer may request additional information.
5. Reviewer approves or rejects the resolution claim.
6. If approved, the issue becomes `Resolved`.
7. A user may submit a reopening request if the problem persists.
8. Reopening requests receive appropriate review.

This helps preserve trust in the platform.

## 15. Notification flow

Users should receive relevant updates without being overwhelmed.

| Event | Recipient |
|---|---|
| Report approved | Reporter |
| Report rejected | Reporter |
| New comment | Relevant followers, based on preferences |
| Issue status changed | Reporter and followers |
| Project proposal approved | Proposer |
| Volunteer application approved | Applicant |
| Project milestone completed | Project followers |
| Resolution verified | Reporter and followers |
| Organization invitation | Authorized representative |

Users should be able to control nonessential notifications.

---

# PART V: IMPLEMENTATION PRIORITIES

## 16. Recommended development order

We should not implement every role simultaneously.

| Release | User flows |
|---|---|
| **MVP v1.0** | Visitor, Registered User, Issue Reporter, Moderator, Administrator |
| **v1.1** | Project Proposer, Project Coordinator, Volunteer |
| **v1.2** | Organization Representative |
| **v2.0** | Service Provider, Sponsor |

This keeps the initial application manageable while preserving the expanded WorldPatch vision.

## 17. Recommended navigation

**Public navigation**
- Explore Map
- Issues
- Projects
- How It Works
- About
- Sign In

**Registered user navigation**
- My Dashboard
- My Reports
- Following
- My Projects
- Notifications
- Profile

**Project coordinator navigation**
- Project Overview
- Milestones
- Tasks
- Participants
- Permissions
- Resources
- Updates
- Verification

**Organization navigation**
- Organization Dashboard
- Assigned Issues
- Projects
- Team
- Reports
- Settings

**Administration navigation**
- Moderation Queue
- Users
- Roles
- Organizations
- Categories
- Audit Logs
- System Settings

Navigation items should appear according to permissions and enabled product modules.

## 18. Key architecture decisions

1. **One user account, multiple capabilities.** Avoid creating separate accounts for volunteers, reporters, and coordinators.
2. **Organization-scoped permissions.** A representative's authority must be limited to their organization.
3. **Separate issue and project lifecycles.** Projects can relate to multiple issues, and an issue can have multiple proposed solutions.
4. **Independent verification.** Resolution claims should be reviewable and auditable.
5. **Feature-based modules.** Project and commercial functionality can be introduced without rebuilding the reporting system.
6. **API-first workflows.** The same business operations should support the website and future Android application.

## 19. What we should design next

These flows establish the foundation for:
- Screen-by-screen UX specifications.
- User stories and acceptance criteria.
- Role and permission matrices.
- Issue and project state diagrams.
- REST API contracts.
- Database entities and relationships.

**My recommendation is to design the screen-by-screen UX flows next**, starting with Visitor, Registered User, and Issue Reporter.

Those three flows will define the first public experience and provide a practical foundation for implementation with GitHub Copilot.

The main design change from our earlier specifications is that WorldPatch now supports both **issue reporting and community improvement projects**, with separate permissions, workflows, and verification requirements.
