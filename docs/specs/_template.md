# Spec: <Feature name>

- **Status:** Draft | Approved | In progress | Done
- **Phase:** <roadmap phase>
- **Areas:** API `Features/<Area>` · Web `features/<area>`

## 1. Intent
Why this feature exists and what problem it solves. 2–3 sentences.

## 2. User stories
- As a <role>, I want <action> so that <benefit>.

## 3. Acceptance criteria
- [ ] Given <context>, when <action>, then <result>.
- [ ] ...

## 4. Out of scope
- ...

## 5. Data changes
| Entity | Change | Migration name |
|---|---|---|
| | | |

## 6. API contract
| Method | Route | Request | Response | Errors |
|---|---|---|---|---|
| | | | | |

## 7. UI
- Pages and components to add or change (under `features/<area>/`).
- States: loading, empty, error, success.

## 8. Tests
- Backend unit: ...
- Backend integration: ...
- Frontend unit: ...
- E2E journey: ...

## 9. Claude execution plan
- Skills used: e.g. `dotnet-feature-slice`, `angular-feature`, `ef-migration`
- Subagents: e.g. `dotnet-implementer` ∥ `angular-implementer`, then `test-writer`, `code-reviewer`
- MCP checks: e.g. SQL MCP to verify the schema, Playwright MCP to verify the UI

## 10. Open questions
- ...
