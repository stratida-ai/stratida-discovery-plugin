# PRD: Stalled Application Visibility in the Onboarding Queue

| | |
|---|---|
| **Status** | Draft, ready for engineering review |
| **Author** | Clara (Proxy PM Discovery Agent) |
| **Date** | 2026-12-07 |
| **Primary persona** | Operations Manager |
| **Scope classification** | Derived Logic (UI + API, plus an index-only DB migration) |
| **Source of truth** | [onboarding-architecture-spec.md](./onboarding-architecture-spec.md) |

---

## 1. Problem Statement
Operations managers can't tell from the main Onboarding Queue which applications are stuck in Underwriting. The backend already works out which applications are stalled (`IsStalledFlag`), but the queue doesn't show it. The list also isn't ordered by urgency. Managers have to find stalled work by hand, so the applications that have waited longest get overlooked.

## 2. Goals & Non-Goals

### Goals
- **G1:** Mark stalled applications clearly in the main queue.
- **G2:** By default, list stalled applications first, longest-stalled first, so managers work on the oldest delays first.
- **G3:** Deliver this without changing the API contract (DTO) and without adding database columns.

### Non-Goals (this release)
- Changing the definition of "stalled" (threshold, stages, or how time is measured).
- Tracking how long an application has actually been in a stage (would need a new field recording when it entered the stage).
- Showing how long an application has been stalled (for example a "Last Updated" column).
- Adding filters, column-header sorting, or paging to the queue.
- Notifications or alerts outside the queue screen.

## 3. User Persona & Primary Scenario
**Operations Manager:** oversees the onboarding pipeline and makes sure applications move through Underwriting on time.

> *"When I open the Onboarding Queue, I want stalled applications flagged and listed at the top, oldest first, so I can follow up on the worst delays straight away."*

## 4. Current State (As-Is)

| Layer | Component | Current behaviour |
|---|---|---|
| UI | `OnboardingQueueGrid` (`/onboarding/queue`) | 5 columns: Application ID, Client Name, Submitted Date, Current Stage, Assigned Underwriter. Nothing shows stalled status. Application ID is marked as the sorted column (`isSorted: true`). |
| API | `GET /api/onboarding/applications` | Returns every application, unpaged. Computes `IsStalledFlag`. Accepts `sortBy` (default `SubmittedDate`) but **ignores it**. |
| Contract | `ApplicationSummaryDto` | Already includes `IsStalledFlag` and `LastUpdatedUtc`. Neither is displayed. |
| Data | `dbo.OnboardingApplications` | Indexed on `ApplicationId` (PK), `SubmittedDate` and `CurrentStage`. **`LastUpdatedUtc` has no index.** |

### Existing business rule (unchanged)
```
IsStalledFlag = CurrentStage == "Underwriting"
             && LastUpdatedUtc < DateTime.UtcNow.AddDays(-5)
```

## 5. Confirmed Decisions (from Discovery)

| # | Question | Decision |
|---|---|---|
| D1 | Does the current stalled definition fit? | **Yes.** Keep: Underwriting stage, no update for more than 5 days. |
| D2 | How should stalled status appear? | **A simple badge or row highlight is enough.** |
| D3 | How should stalled items be prioritised? | **By timeline:** stalled first, then oldest `LastUpdatedUtc` first. *(Clara's reading of the answer; confirm at review.)* |

## 6. Functional Requirements

| ID | Requirement | Priority |
|---|---|---|
| FR-1 | Every application where `IsStalledFlag = true` shows a visible "Stalled" indicator in the queue. | Must |
| FR-2 | The indicator uses text or an icon, not colour alone (see NFR-3). | Must |
| FR-3 | Applications that aren't stalled look the same as today. | Must |
| FR-4 | By default, stalled applications appear above all others. | Must |
| FR-5 | Stalled applications are ordered by `LastUpdatedUtc`, oldest first. | Must |
| FR-6 | Applications that aren't stalled keep the existing default order (`SubmittedDate`) underneath. | Must |
| FR-7 | The grid's sort indicator matches the order actually used (remove the misleading `isSorted` on Application ID). | Should |
| FR-8 | The API applies the `sortBy` parameter instead of ignoring it. | Should |
| FR-9 | Stalled applications with no assigned underwriter are visually distinct. | Could, *pending decision (OQ-4)* |

## 7. Acceptance Criteria

| # | Given | When | Then |
|---|---|---|---|
| AC-1 | An application in `Underwriting` last updated 6 days ago | The manager opens the queue | It shows the Stalled indicator and appears in the stalled group at the top |
| AC-2 | An application in `Underwriting` last updated 3 days ago | The manager opens the queue | It shows no indicator |
| AC-3 | An application in `Underwriting` last updated **exactly** 5 days ago | The manager opens the queue | It shows **no** indicator (the rule is strictly more than 5 days) |
| AC-4 | An application in any stage other than `Underwriting`, of any age | The manager opens the queue | It never shows the indicator |
| AC-5 | Two stalled applications, last updated 10 days and 6 days ago | The manager opens the queue | The 10-day application appears above the 6-day one |
| AC-6 | A mix of stalled and non-stalled applications | The manager opens the queue | All stalled ones come first, then non-stalled ones ordered by `SubmittedDate` |
| AC-7 | A colour-blind user | They view the queue | They can identify stalled rows from the text or icon alone |

## 8. Non-Functional Requirements

| ID | Category | Requirement |
|---|---|---|
| NFR-1 | Performance | The ordering runs in the database query, not in application memory, and is backed by an index (see TD-4). |
| NFR-2 | Layout | Use no more than the 2 free column slots (7-column limit, 5 in use). Fit the fixed 1024px container without clipping (`overflowX: hidden`). |
| NFR-3 | Accessibility | Stalled status must not be conveyed by colour alone. |
| NFR-4 | Testability | The stalled rule can be unit-tested with a controlled clock. |
| NFR-5 | Security | Visibility follows the existing access rules. Confirm who can access the endpoint (OQ-6). |
| NFR-6 | Freshness | Stalled status is accurate as of page load. Acceptable staleness to be confirmed (OQ-3). |

## 9. Technical Design

### 9.1 UI Layer: `OnboardingQueueGrid`
- **TD-1:** Render the stalled indicator from `IsStalledFlag` with a custom cell or row renderer (`onRender` / row styling). No columns use custom rendering today.
  - **Option A (recommended):** row highlight plus a text or icon marker in an existing cell. **Uses no column slot.**
  - **Option B:** a dedicated "Status" badge column. **Uses 1 of the 2 free slots.** Check it fits within the 1024px width (current columns' max widths add up to 800px).
- **TD-2:** Remove or correct `isSorted: true` on `col1` (Application ID) so the indicator matches the order the server returns.
- No column-header sorting (`onColumnClick`) in this release.

### 9.2 API Layer: `GET /api/onboarding/applications`
- **TD-3:** Add the default order: `IsStalledFlag DESC`, then `LastUpdatedUtc ASC` for stalled rows, then `SubmittedDate`.
- **TD-3a:** The stalled expression must be translatable to SQL so ordering happens in the database. Confirm how `_repository.QueryApplications()` works (whether it returns a database query or in-memory results).
- **TD-3b:** Apply the `sortBy` parameter, limited to the indexed fields `ApplicationId`, `SubmittedDate` and `CurrentStage`. Check for other callers before changing its behaviour (OQ-7).
- **TD-3c (recommended):** Move the 5-day threshold and the `"Underwriting"` value into configuration, and inject a clock instead of calling `DateTime.UtcNow` directly.
- **Contract:** `ApplicationSummaryDto` stays the same.

### 9.3 Data Layer: `dbo.OnboardingApplications`
- **TD-4:** Add a composite non-clustered index:
  ```sql
  CREATE INDEX IX_OnboardingApplications_CurrentStage_LastUpdatedUtc
      ON dbo.OnboardingApplications (CurrentStage, LastUpdatedUtc);
  ```
  This matches both parts of the stalled rule and respects the "server-side sort on indexed fields only" constraint. The existing `IX_OnboardingApplications_CurrentStage` may be redundant afterwards; DBA to review.
- **No new columns.**

### 9.4 Impact Summary

| Layer | Change | Size |
|---|---|---|
| UI | Indicator rendering, fix the sort indicator | Small |
| API | Default ordering, apply `sortBy`, optional config and clock injection | Small–Medium |
| Contract | None | — |
| Data | 1 index migration | Small |

## 10. Constraints
- At most **7 grid columns**. 5 are used, 2 are free.
- Fixed **1024px** container with **overflow hidden**, so extra width is clipped rather than scrolled.
- **The server can only sort on indexed fields** (`serverSideSortIndexedOnly: true`).
- The endpoint has **no paging** and returns the full list.

## 11. Risks

| ID | Risk | Impact | Mitigation |
|---|---|---|---|
| R-1 | **The 5-day count restarts on any edit.** The rule uses `LastUpdatedUtc`, not when the application entered the stage. A trivial edit clears stalled status. | Some stalled applications may be hidden | Accepted for this release (D1). Revisit time-in-stage tracking later. |
| R-2 | **The ordering is done in memory.** If the stalled expression can't be translated to SQL, the whole table is sorted in application memory. | Performance gets worse as volume grows | TD-3a: confirm repository behaviour before build. |
| R-3 | **No paging.** Payload and sort cost grow with the number of applications. | Performance | Log paging as follow-up work. Keep the ordering on the server so paging can be added later. |
| R-4 | **The stage check is case-sensitive.** It only matches the exact text `"Underwriting"`. | Applications could be missed | Confirm stage values are stored consistently. |
| R-5 | **Time zones.** `SubmittedDate` has no UTC marker, while the cutoff and `LastUpdatedUtc` are UTC. | Ordering or display inconsistencies | Confirm how `SubmittedDate` is stored. |
| R-6 | **Changing `sortBy` behaviour** may affect other callers of the endpoint. | Regressions elsewhere | OQ-7: check for other callers. |
| R-7 | **No time shown.** A badge alone doesn't show how long an application has been stalled. | Managers have less context | The order gives a hint. A "Last Updated" column could come later. |

## 12. Open Questions

| ID | Question | Owner |
|---|---|---|
| OQ-1 | Confirm D3: stalled first, then oldest last update first? | Ops stakeholder |
| OQ-2 | Should the 5 days be calendar days (24-hour periods) or business days? Weekends currently count. | Ops stakeholder |
| OQ-3 | Is status as of page load acceptable, or does the queue need to refresh automatically? | Ops stakeholder |
| OQ-4 | Should stalled applications with no assigned underwriter be highlighted differently? | Ops stakeholder |
| OQ-5 | Row highlight (Option A) or badge column (Option B)? | Product / UX |
| OQ-6 | Who is allowed to call `GET /api/onboarding/applications`? No authorization attribute is visible in the controller. | Engineering / Security |
| OQ-7 | Are there other callers of this endpoint besides `OnboardingQueueGrid`? | Engineering |
| OQ-8 | Does `_repository.QueryApplications()` return a database query that ordering can be added to? | Engineering |

## 13. Out of Scope / Future Considerations
- Measuring time actually spent in a stage. This would need a new column recording when an application entered its stage (net-new full-stack work).
- A configurable threshold managed by the business, with per-stage rules.
- A "Last Updated" or "Days Stalled" column (uses the second free slot).
- Paging, filtering, and column-header sorting on the queue.
- Proactive alerts for stalled applications.

## 14. Test Strategy
- **Unit (API):** test the stalled rule at the boundaries (4.99, 5.00 and 5.01 days) and for non-Underwriting stages, using a controlled clock.
- **Unit (API):** test the ordering: stalled before non-stalled, oldest `LastUpdatedUtc` first within the stalled group, `SubmittedDate` order for the rest.
- **Integration:** confirm the ordering runs in SQL, by checking the generated query or execution plan, and uses the new index.
- **UI:** check the indicator renders only for stalled rows, works without colour, and doesn't clip within 1024px.
- **Regression:** check `sortBy` behaves correctly for each indexed field.
