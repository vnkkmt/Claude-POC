---
description: Draft a feature spec in docs/specs/ from the template, then stop for review (no code)
argument-hint: <feature name and short description>
allowed-tools: Read, Glob, Grep, Write(docs/specs/**), Edit(docs/specs/**)
---

# New feature: draft the spec, then stop

Feature request: $ARGUMENTS

Your only job in this command is to produce a **draft spec** for review. You do not implement anything.

## 1. Check the input

If the feature request above is empty, ask what the feature is (name + a sentence or two of intent) and stop.

## 2. Pick the spec file name

- Use a kebab-case slug for `docs/specs/<slug>.md`.
- If the feature matches one in `docs/folder-structure.md`, use its spec name: `projects.md`, `tasks-board.md`, `task-comments.md`, `dashboard.md`.
- If `docs/specs/<slug>.md` **already exists, don't overwrite it.** Show a short summary of it and ask whether to revise it or use a different name. Then stop.

## 3. Gather context (read-only)

Read these before writing:
- `docs/specs/_template.md`: the structure to follow
- `CLAUDE.md`, `src/api/CLAUDE.md`, `src/web/CLAUDE.md`: rules the spec must respect
- `docs/folder-structure.md`: feature names and where code lives
- Other specs in `docs/specs/`, to stay consistent
- Existing code in the affected areas (`src/api/src/TaskFlow.*/**/Features/<Area>/`, `src/api/src/TaskFlow.Domain/Entities/`, `src/web/src/app/features/<area>/`), so the data changes and API contract fit what's already there

## 4. Draft the spec

Follow the template's sections **exactly and in order** (1–10). Specifically:
- **Header**: Status `Draft`. Areas use the shared feature names (API `Features/<Area>` · Web `features/<area>`).
- **§3 Acceptance criteria**: concrete, testable `Given / When / Then` checkboxes, including error paths.
- **§4 Out of scope**: be explicit, to stop scope creep.
- **§5 Data changes**: entities, fields, and relationships, plus a PascalCase migration name per change.
- **§6 API contract**: method, route, request/response DTO shapes, and error codes. Follow `src/api/CLAUDE.md`: errors are RFC 7807 ProblemDetails (400 validation, 404 missing, 409 conflict; `TaskItem` RowVersion → 409), lists return `PagedResult<T>`, never entities.
- **§7 UI**: pages/components under `features/<area>/` and the loading / empty / error / success states.
- **§8 Tests**: backend unit, backend integration, frontend unit and E2E. Each acceptance criterion maps to at least one test.
- **§9 Claude execution plan**: name `dotnet-feature-slice` for the backend, plus any other relevant skills, subagents and MCP checks.
- **§10 Open questions**: everything you don't know.

**Don't invent requirements.** If something isn't in the request or the repo, either mark it `(assumption)` inline or put it in §10. Keep the spec tight: a reviewer should read it in a few minutes.

## 5. Write the spec

Create **only** `docs/specs/<slug>.md`.

## 6. Stop for review

Reply with:
1. The spec path
2. A 3–5 line summary of the feature as specified
3. Key assumptions you made
4. The open questions from §10

Then end with: **"No code has been written. Review the spec. I'll make edits or start implementation once you approve it."**

### Hard rules for this command
- Don't create, modify or delete any file other than `docs/specs/<slug>.md`.
- No code, tests, migrations, `npm run gen:api`, package installs, branches or commits.
- Don't start implementation in this turn, even if the feature looks trivial.

## 7. If plan mode is active

You can't write the spec file in plan mode. Put the full spec draft in the plan file and call ExitPlanMode. Once it's approved, write it to `docs/specs/<slug>.md` and stop as in step 6.

## 8. After review

- If the user asks for changes, edit the spec only, then stop again for review.
- Change Status to `Approved` only when the user explicitly approves the spec. Implementation (backend first, via `dotnet-feature-slice`) starts after that, in a later turn.
