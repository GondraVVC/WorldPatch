# Instructions for GitHub Copilot: WorldPatch

Read `WorldPatch-README.md`, `WorldPatch-Spec.md`, `WorldPatch-Architecture.md`, and `WorldPatch-Plan.md` before proposing changes.

## Nonnegotiable implementation conventions
- Use ASP.NET Core, C#, MVC/Razor, jQuery, REST/JSON, SQL Server and Dapper. Do not introduce React, EF Core for business data, PostgreSQL, microservices or a native mobile client without a deliberate decision.
- Keep controllers thin and application rules in services; use dependency injection and async/cancellation where appropriate.
- Parameterize all SQL; use explicit transactions when multiple writes must succeed together.
- Keep DB SQL login credentials separate from OIDC user authentication; never store external provider passwords.
- Public API returns only published, privacy-safe data. Enforce ownership and moderator policies server-side.
- Version migrations; do not silently mutate production schema or drop data.
- Add tests for every business rule and endpoint; prioritize auth, unpublished-content leakage and duplicate-vote tests.
- Prefer the simplest working vertical slice. Explain assumptions and list changed files after each task.

## Suggested first Copilot prompt
"Read all WorldPatch Markdown documents. Implement only the M1 first vertical slice: create the ASP.NET Core solution structure, SQL Server migration for Categories, Dapper repository, public GET /api/v1/categories endpoint, and a Razor/jQuery page that displays categories. Add tests and setup instructions. Do not add authentication or issue reporting yet. Show a short implementation plan before editing files."

## Completion checklist for each task
- Builds cleanly and tests pass.
- API behavior matches specification, with correct anonymous/authenticated policy.
- SQL is parameterized and migration is reproducible.
- Inputs validated, errors handled consistently, no secrets committed.
- README/setup steps updated.

## Tooling safety rules (avoid hung terminal commands)
- Never chain multiple statements with `;` or multi-line PowerShell blocks with `$variables` in a single `run_command_in_terminal` call; run one simple, atomic command at a time.
- Never use shell `Copy-Item`/`Move-Item`/`Rename-Item` to reorganize source files; use the `create_file`, `get_file` and `remove_file` tools instead. Shell file operations can hang on confirmation prompts or file locks when files are open in the IDE.
- Double-check destination paths passed to `create_file` are relative to the solution root (e.g. `src/WorldPatch.Host/...`), never re-prefixed with the repository/solution folder name, to avoid creating duplicate nested directory trees.
- After any bulk file creation, verify the resulting file tree with a single read-only `Get-ChildItem` command before continuing, rather than assuming paths landed correctly.
- Prefer `-Force` and other non-interactive flags on any unavoidable shell command, and avoid commands that could wait on stdin.
