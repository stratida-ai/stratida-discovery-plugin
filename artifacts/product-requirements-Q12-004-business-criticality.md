# Product Requirements Document: Business Criticality Tracking in the Onboarding Queue

> **Scenario ID:** Q12-004
> **Author:** Clara (Proxy PM Discovery Agent)
> **Source of truth:** `context/onboarding-architecture-spec.md`
> **Discovery method:** `clara-grill` interview (3 rounds, 12 decisions)
> **Depends on:** Q12-003 (`product-requirements-Q12-003-stalled-application-visibility.md`)
> **Status:** Draft, ready for engineering review

---

- **Business Objective & User Persona:**
  - **Persona:** Operations managers who triage onboarding applications from the main Onboarding Queue (`/onboarding/queue`).
  - **Objective:** Let managers record how important each application is to the business and use that to decide what to work on first. Q12-003's stalled flag tells managers *what is stuck*. Criticality tells them *what matters*. Together they set the order of the queue. No criticality concept exists anywhere in the system today.

- **Confirmed Functional Requirements:**
  - **FR-1: Criticality levels.** Each application has a business criticality of **High**, **Medium**, **Low**, or **Not set**.
    - *AC-1.1:* Only these three levels can be saved. Any other value is rejected.
    - *AC-1.2:* "Not set" is stored as an empty value (null), not as a level.
  - **FR-2: Starting value.** All existing applications, and all new ones, start as **Not set**. No data is backfilled.
  - **FR-3: Criticality column.** Add a **Criticality** column to the Onboarding Queue, in the 7th and last available column slot.
    - *AC-3.1:* Every row shows its current level, or a clear "Not set" state.
    - *AC-3.2:* Levels must not depend on color alone. Each needs a text label, or an icon with an accessible label.
    - *AC-3.3:* All 7 columns fit inside the 1024px container with nothing clipped, including cell padding.
  - **FR-4: Edit in the cell.** Operations managers set or change criticality using a dropdown directly in the Criticality cell.
    - *AC-4.1:* Selecting a level saves it, and the new value shows without a full page reload.
    - *AC-4.2:* If a save fails, the cell goes back to its previous value and an error message appears.
    - *AC-4.3:* Managers can set a level back to Not set.
  - **FR-5: Who can edit.** Only **operations managers** can change criticality. Everyone else sees the column read-only, with no dropdown.
    - *AC-5.1:* The new save endpoint rejects requests from users who aren't operations managers, even if the UI is bypassed.
  - **FR-6: Don't reset the stalled rule.** Saving criticality must **not** change `LastUpdatedUtc`.
    - *AC-6.1:* A stalled application (Underwriting, no update in more than 5 days) is still flagged as stalled after its criticality is changed.
  - **FR-7: Queue order.** On load, the queue is ordered by:
    1. Stalled first (`IsStalledFlag = true`), as defined in Q12-003.
    2. Then criticality: High → Medium → Low → Not set.
    3. Then oldest `SubmittedDate` first.
    - *AC-7.1:* The order is deterministic and the same on every reload.
    - *AC-7.2:* After a criticality edit, the row moves to its new position, either right away or on the next refresh (see Open Questions).
    - *AC-7.3:* The grid's sort indicator matches the order shown. (This carries over from Q12-003 AC-3.3.)

- **Codebase Grounding & Technical Impact Assessment:**
  - **Scope Classification:** **Net-New Full-Stack (UI + API + Schema).** No criticality data exists in `dbo.OnboardingApplications`, in `ApplicationSummaryDto`, or in `OnboardingQueueGrid`. Adding it needs a database column, an API contract change, a new endpoint for saving, and a UI column that can be edited.
  - **UI Layer Impact:**
    - **Component:** `OnboardingQueueGrid` (React, Fluent UI `DetailsList`), route `/onboarding/queue`.
    - **New column:** "Criticality", bound to the new DTO field. Its `onRender` shows a label for read-only users and a dropdown editor for operations managers. No column uses `onRender` today, and the grid uses `SelectionMode.none`, so editable cells are new to this component.
    - **Column budget:** After Q12-003 this uses **7 of 7** slots. No slots are left.
    - **Layout:** The 5 existing columns add up to 800px at maximum width, and Q12-003's stalled column adds about 100px. That leaves roughly **124px** for criticality *before cell padding*, in the `fixed-grid-container` (`maxWidth: 1024px`, `overflowX: 'hidden'`, which clips content instead of scrolling). The recommended maximum width is about 100px.
    - **Ordering:** Extend Q12-003's ordering of `items: ApplicationSummaryDto[]` on the screen to the three-level order in FR-7.
    - **Permissions in the UI:** The screen needs to know the current user's role to decide whether to show the editor. The spec doesn't describe how roles reach the UI (see Open Questions).
  - **API / Contract Layer Impact:**
    - **`ApplicationSummaryDto`:** Add a nullable criticality property (High, Medium or Low). It's returned by `GET /api/onboarding/applications` (`OnboardingController.GetApplications`).
    - **New save endpoint (needs design):** Sets or clears the criticality of one application. Requirements:
      - Check that the value is one of the allowed levels.
      - Enforce the operations-manager role (FR-5).
      - Don't touch `LastUpdatedUtc` (FR-6).

      The spec documents no endpoint for saving changes today.
    - **`sortBy`:** Unchanged. It's still accepted but ignored, and ordering stays on the screen.
  - **Data / Schema Layer Impact:**
    - **`dbo.OnboardingApplications`:** Add one **nullable** criticality column (a short string, or a constrained type limited to the three levels). Existing rows stay null (Not set). No backfill.
    - **Index:** None required while ordering happens on the screen. It would be required if ordering moves to the server, because `serverSideSortIndexedOnly: true`.
  - **Existing Business Rules Impacted:**
    - **Stalled rule** (`CurrentStage == "Underwriting" && LastUpdatedUtc < UtcNow − 5 days`, hardcoded `AddDays(-5)`): **logic unchanged**, but **at risk**. Any save that bumps `LastUpdatedUtc` would reset the stalled clock. FR-6 protects against this.
    - **Q12-003 stalled-first ordering:** **extended** with criticality as the second sort key.
    - **No filtering in the controller:** unchanged.

- **Open Questions:**
  - **What updates `LastUpdatedUtc` today?** Is it set by application code, a database trigger, or an ORM convention? FR-6 can't be guaranteed until engineering confirms the save endpoint can avoid it. — **Priority:** P0 (blocking); **Resolve:** Before implementation
  - **Is there a role or permission mechanism that can identify operations managers?** It's needed on the API (enforcement) and in the UI (show or hide the editor). The spec doesn't describe roles. — **Priority:** P0 (blocking); **Resolve:** Before implementation
  - **How should the new save endpoint be designed** (route, method, payload, validation, error responses)? — **Priority:** P1 (high); **Resolve:** Before implementation
  - **After an edit, should the row move to its new position right away, or only on the next refresh?** Moving right away can make the row "jump" away from the manager's cursor. — **Priority:** P1 (high); **Resolve:** Before implementation
  - **How should each level look in the cell** (label, icon, color with accessible text), and how should "Not set" appear? — **Priority:** P2 (medium); **Resolve:** During implementation
  - **Should criticality changes keep a history** (who changed it, and when)? The spec has no audit structure, so this would add columns or a table. — **Priority:** P2 (medium); **Resolve:** Post-release
  - **Should criticality eventually be supplied by another system at intake,** instead of being set by hand? The spec doesn't describe how applications come in. — **Priority:** P3 (low); **Resolve:** Post-release

- **Risks:**
  - **Edits silently clear the stalled flag.** *Likelihood: Medium / Impact: High.* If saving criticality updates `LastUpdatedUtc`, a manager who marks a stalled application **High** pushes it *out* of the stalled group. That defeats both Q12-003 and this feature. *Mitigation:* FR-6, AC-6.1, an automated test, and the P0 open question.
  - **Column clipping.** *Likelihood: Medium / Impact: Medium.* With 7 columns, the total maximum width is about 1000px before padding, inside a 1024px container that clips (`overflowX: 'hidden'`). *Mitigation:* Cap the width at about 100px, use short labels, and test at maximum width with padding. If needed, reduce the maximum width of existing columns (for example, Client Name at 220px).
  - **No role model.** *Likelihood: Unknown / Impact: High.* If the system can't identify operations managers, FR-5 can't be enforced and anyone could change criticality. *Mitigation:* the P0 open question. Don't ship editing without enforcement on the server.
  - **Concurrent edits.** *Likelihood: Low / Impact: Low.* Two managers editing the same row: the last save wins. *Mitigation:* Acceptable for the first release. Revisit together with change history.
  - **Load grows with the queue.** *Likelihood: Medium over time / Impact: Medium.* The full list is returned with no paging, and ordering on the screen gets more expensive as the queue grows. *Mitigation:* Same as Q12-003. If paging is added later, move ordering to the server and add an index on the criticality column.

- **Considerations:**
  - **Release order:** Q12-004 assumes Q12-003's stalled column and stalled-first order exist. Ship it **with or after** Q12-003.
  - **No column slots left:** after this, any new column (for example, `LastUpdatedUtc` or "days idle") means replacing a column or changing the layout.
  - **First editable cell in the grid:** this sets a pattern for interaction, permissions and error handling that future editable columns will likely reuse.
  - **"Not set" is useful information:** unreviewed applications sort below Low, so managers can see what they haven't triaged yet.
  - **Accessibility:** the dropdown must be keyboard-operable and labeled for screen readers.

- **Out of Scope:**
  - Filtering the queue by criticality.
  - History of criticality changes (who changed it, and when).
  - Criticality supplied by another system, or automatic derivation from `CreditScoreTier`, `CountryCode` or other fields.
  - Server-side sorting, fixing the ignored `sortBy` parameter, pagination, and new indexes.
  - Editing any other field in the queue.
  - Changes to the stalled rule itself (threshold, stages, true time in stage).
  - Alerts or notifications based on criticality.
