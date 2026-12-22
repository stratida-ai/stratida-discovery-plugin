# Product Requirements Document: Stalled Application Visibility in the Onboarding Queue

> **Scenario ID:** Q12-003
> **Author:** Clara (Proxy PM Discovery Agent)
> **Source of truth:** `context/onboarding-architecture-spec.md`
> **Status:** Draft, ready for engineering review
> **Related:** Q12-004 (`product-requirements-Q12-004-business-criticality.md`) depends on this initiative and extends its ordering.
> **Last updated:** 2026-12-08: order within each group settled (oldest `SubmittedDate` first). Q12-004 link added.

---

- **Business Objective & User Persona:**
  - **Persona:** Operations managers who watch the onboarding pipeline from the main Onboarding Queue (`/onboarding/queue`).
  - **Objective:** Let managers spot stalled applications at a glance, without leaving the queue or checking each record, so they can step in before onboarding is delayed further. Today the system already works out which applications are stalled (`IsStalledFlag`), but the queue doesn't show it.

- **Confirmed Functional Requirements:**
  - **FR-1: Keep today's stalled rule as it is.** An application counts as stalled when its stage is exactly `"Underwriting"` and the record hasn't been updated in more than 5 days (`LastUpdatedUtc < DateTime.UtcNow − 5 days`). The rule doesn't change.
  - **FR-2: Show a stalled indicator column.** Add **one** new column to the Onboarding Queue that shows `IsStalledFlag`.
    - *AC-2.1:* Every application where `IsStalledFlag = true` shows a clear stalled indicator in that row.
    - *AC-2.2:* Applications where `IsStalledFlag = false` show nothing in the column (or a neutral state), so stalled rows stand out.
    - *AC-2.3:* The indicator must not depend on color alone. It needs a text label or icon with an accessible label.
    - *AC-2.4:* The grid ends up with no more than 6 of its 7 allowed columns, all visible inside the 1024px container with no clipping.
  - **FR-3: Bring stalled applications to the top.** When the queue loads, all stalled applications appear above all non-stalled ones.
    - *AC-3.1:* Every row with `IsStalledFlag = true` comes before every row with `IsStalledFlag = false`.
    - *AC-3.2:* Within the stalled group and the non-stalled group, rows are ordered by oldest `SubmittedDate` first. The order is deterministic and the same on every reload. *(When Q12-004 ships, business criticality becomes a tiebreaker between stalled status and `SubmittedDate`.)*
    - *AC-3.3:* The grid's sort indicator matches the order actually shown. It must not keep marking Application ID as sorted (`isSorted: true` on `col1`) when it isn't.
  - **FR-4: No new data captured.** The feature uses only data the API already returns. Nothing new is stored.

- **Codebase Grounding & Technical Impact Assessment:**
  - **Scope Classification:** **UI-Only Pass-Through.** `IsStalledFlag` is already in the API response (`ApplicationSummaryDto`). Because the endpoint returns the full list with no paging, stalled-first ordering can be done on the client. *(If engineering decides to do the ordering in the API instead, this becomes Derived Logic (UI + API). The database is still unaffected either way. See Open Questions.)*
  - **UI Layer Impact:**
    - **Component:** `OnboardingQueueGrid` (React, Fluent UI `DetailsList`), route `/onboarding/queue`.
    - **New column:** "Stalled" indicator bound to `IsStalledFlag` (`bool`), using an `onRender` to show the indicator. No column uses `onRender` today. A narrow width (about 80–100px) is recommended.
    - **Layout:** The current columns add up to 800px at maximum width (before cell padding). Adding about 100px gives roughly 900px, inside the `fixed-grid-container` with `maxWidth: 1024px`. Because `overflowX: 'hidden'` **clips** content instead of scrolling, the final widths including padding must stay under 1024px.
    - **Column budget:** This uses 6 of 7 slots and leaves **1** free. `LastUpdatedUtc`, `CountryCode` and `CreditScoreTier` stay hidden.
    - **Ordering:** Sort the `items: ApplicationSummaryDto[]` array so stalled rows come first before it's passed to `DetailsList`. Fix the misleading `isSorted: true` on `col1` (Application ID).
    - **No interactive sorting:** No column gets `onColumnClick`. Click-to-sort stays out of scope.
  - **API / Contract Layer Impact:**
    - **Endpoint:** `GET /api/onboarding/applications` (`OnboardingController.GetApplications`). **No contract change.** `ApplicationSummaryDto.IsStalledFlag` is already returned.
    - **No change** to the `sortBy` parameter. It's still accepted but ignored (today's behavior).
  - **Data / Schema Layer Impact:** **None required.** `dbo.OnboardingApplications` stays as it is. No new columns or indexes are needed, because the ordering doesn't happen in the database.
  - **Existing Business Rules Impacted:**
    - **Stalled rule** (`CurrentStage == "Underwriting" && LastUpdatedUtc < UtcNow − 5 days`, hardcoded `AddDays(-5)`): **displayed as it is, not changed.**
    - **Grid default sort indicator** (`isSorted: true` on `ApplicationId`): **changed.** It must reflect the stalled-first order (AC-3.3).
    - **API default `sortBy = "SubmittedDate"`** (ignored in practice): not changed.

- **Open Questions:**
  - ~~**Within the stalled and non-stalled groups, what order should rows follow?**~~ **Resolved 2026-12-08 (during Q12-004 discovery):** oldest `SubmittedDate` first. See AC-3.2.
  - **Should the stalled-first order be done on the client (recommended, UI-only) or in the controller after the flag is calculated (UI + API)?** — **Priority:** P1 (high); **Resolve:** Before implementation
  - **What exact header and indicator should the column use** (for example, a "Stalled" header with a warning icon and text)? — **Priority:** P2 (medium); **Resolve:** During implementation
  - **Should the stalled indicator show to every role that sees the queue, or only to operations managers?** The spec doesn't describe role-based column visibility. — **Priority:** P2 (medium); **Resolve:** Before implementation
  - **Should we later fix the rule to measure true time spent in Underwriting?** That needs a stage-entry timestamp, which doesn't exist (a net-new full-stack change). It was explicitly deferred. — **Priority:** P3 (low); **Resolve:** Post-release

- **Risks:**
  - **The rule can hide stuck applications.** *Likelihood: Medium / Impact: High.* The rule measures time since the last update, not time in Underwriting, so any small edit resets the clock. An application can sit in Underwriting for weeks without being flagged, and managers may trust the indicator too much. *Mitigation:* Write the column tooltip or help text to match what the rule actually measures ("No update in 5+ days while in Underwriting"), and track the fix as a follow-up (see Open Questions).
  - **Case-sensitive stage match.** *Likelihood: Low–Medium / Impact: Medium.* Any stage value that isn't exactly `"Underwriting"` (for example `"underwriting"`) is never flagged. *Mitigation:* Check during QA that production stage values match the literal exactly.
  - **Column clipping.** *Likelihood: Low / Impact: Medium.* `overflowX: 'hidden'` silently cuts off content wider than 1024px. *Mitigation:* Keep the new column narrow and test at the container's maximum width, including cell padding.
  - **Load grows with the queue.** *Likelihood: Medium over time / Impact: Medium.* The endpoint returns every application with no paging, and the flag filters on the unindexed `LastUpdatedUtc`. Sorting on the client adds a small extra cost. *Mitigation:* Acceptable at today's volumes. Watch it, and consider paging and an index on `LastUpdatedUtc` if the queue grows.

- **Considerations:**
  - Client-side ordering works only because the endpoint returns the full list. If paging is added later, stalled-first ordering will have to move to the server. The server can't sort on a calculated, unindexed flag without query or index work.
  - Only **1** column slot is left after this change. **Q12-004 (business criticality) plans to use it**, which would leave no slots.
  - The 5-day limit is hardcoded. Changing it later is a Derived Logic change (API), not a UI change.
  - Accessibility: the indicator must work for color-blind users and screen readers.

- **Out of Scope:**
  - Changing the stalled rule (limit, stages, case sensitivity, or measuring true time in stage).
  - Adding a "Last Updated" or "days idle" column (`LastUpdatedUtc`).
  - Filtering the queue (for example, "show stalled only").
  - Click-to-sort on columns (`onColumnClick`) and fixing the ignored `sortBy` parameter.
  - Database schema changes, new indexes, and pagination.
  - Showing `CountryCode` or `CreditScoreTier`.
  - Alerts or notifications for stalled applications.
