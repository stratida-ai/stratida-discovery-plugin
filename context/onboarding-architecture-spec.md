# Architecture Spec: Onboarding Module

> Distilled by **SPEC v2.0** for **Clara**.
> **Source:** local `./pov-sample-repo`
> **Commit:** not a Git repository
> **Distilled on:** 2026-12-09
> **Source files:** `OnboardingQueueGrid.tsx`, `ApplicationSummaryDto.cs`, `OnboardingController.cs`, `ApplicationEntity.sql`

---

## 1. Surface (UI)
- **Route:** `/onboarding/queue` `[inferred]` (`OnboardingQueueGrid.tsx:5`)
- **Component:** `OnboardingQueueGrid` — React + Fluent UI `DetailsList` `[inferred]` (`OnboardingQueueGrid.tsx:2,8,19`)
- **Props:** `items: ApplicationSummaryDto[]` `[inferred]` (`OnboardingQueueGrid.tsx:8`)
- **Interaction:** Read-only (`SelectionMode.none`, no `onColumnClick`, no `onRender`) `[inferred]` (`OnboardingQueueGrid.tsx:9-15,22`)

### Visible Columns (5 of 7 max)
| # | Key | Header | Field | Min/Max Width (px) | Source | Notes |
|---|---|---|---|---|---|---|
| 1 | `col1` | Application ID | `ApplicationId` | 100 / 120 | `OnboardingQueueGrid.tsx:10` | `isSorted: true` (visual default sort indicator) |
| 2 | `col2` | Client Name | `ClientName` | 160 / 220 | `OnboardingQueueGrid.tsx:11` | |
| 3 | `col3` | Submitted Date | `SubmittedDate` | 110 / 130 | `OnboardingQueueGrid.tsx:12` | |
| 4 | `col4` | Current Stage | `CurrentStage` | 120 / 150 | `OnboardingQueueGrid.tsx:13` | |
| 5 | `col5` | Assigned Underwriter | `AssignedUnderwriter` | 140 / 180 | `OnboardingQueueGrid.tsx:14` | Nullable in DB |

### Available in Contract (Not Displayed on Surface)
All 4 fields below are already returned in `ApplicationSummaryDto` (adding any is **UI-Only Pass-Through**, subject to the 2 remaining column slots):
- `CountryCode` (`string`, required) `[inferred]` (`ApplicationSummaryDto.cs:15`)
- `CreditScoreTier` (`string`, nullable) `[inferred]` (`ApplicationSummaryDto.cs:16`)
- `LastUpdatedUtc` (`DateTime`, required) `[inferred]` (`ApplicationSummaryDto.cs:17`)
- `IsStalledFlag` (`bool`, computed in controller) `[inferred]` (`ApplicationSummaryDto.cs:18`, `OnboardingController.cs:29`)

---

## 2. Contract (API)
- **Endpoint:** `GET /api/onboarding/applications` `[inferred]` (`OnboardingController.cs:9,12`)
  - **Controller / Action:** `Stratida.Onboarding.Api.Controllers.OnboardingController.GetApplications` (`OnboardingController.cs:6,10,13`)
  - **Query parameter:** `sortBy` (`string`, default `"SubmittedDate"`) — **accepted but ignored** in the query (`OnboardingController.cs:13,18-32`)
  - **Response:** `IEnumerable<ApplicationSummaryDto>` returned via `.ToList()` (no pagination) (`OnboardingController.cs:13,32`)
- **DTO:** `Stratida.Onboarding.Contracts.ApplicationSummaryDto` (`ApplicationSummaryDto.cs:3-19`)

### Field Lineage (Store → Contract → Surface)
| DB Column (`dbo.OnboardingApplications`) | DB Type / Nullability | Contract Property (`ApplicationSummaryDto`) | Contract Type | Shown in Grid | Citations |
|---|---|---|---|---|---|
| `ApplicationId` (PK) | `VARCHAR(20) NOT NULL` `[declared]` | `ApplicationId` | `string` | Yes | `ApplicationEntity.sql:2`, `ApplicationSummaryDto.cs:8`, `OnboardingQueueGrid.tsx:10` |
| `ClientName` | `NVARCHAR(200) NOT NULL` `[declared]` | `ClientName` | `string` | Yes | `ApplicationEntity.sql:3`, `ApplicationSummaryDto.cs:9`, `OnboardingQueueGrid.tsx:11` |
| `SubmittedDate` | `DATETIME2 NOT NULL` `[declared]` | `SubmittedDate` | `DateTime` | Yes | `ApplicationEntity.sql:4`, `ApplicationSummaryDto.cs:10`, `OnboardingQueueGrid.tsx:12` |
| `CurrentStage` | `VARCHAR(50) NOT NULL` `[declared]` | `CurrentStage` | `string` | Yes | `ApplicationEntity.sql:5`, `ApplicationSummaryDto.cs:11`, `OnboardingQueueGrid.tsx:13` |
| `AssignedUnderwriter` | `NVARCHAR(100) NULL` `[declared]` | `AssignedUnderwriter` | `string` | Yes | `ApplicationEntity.sql:6`, `ApplicationSummaryDto.cs:12`, `OnboardingQueueGrid.tsx:14` |
| `CountryCode` | `CHAR(2) NOT NULL` `[declared]` | `CountryCode` | `string` | No | `ApplicationEntity.sql:7`, `ApplicationSummaryDto.cs:15` |
| `CreditScoreTier` | `VARCHAR(20) NULL` `[declared]` | `CreditScoreTier` | `string` | No | `ApplicationEntity.sql:8`, `ApplicationSummaryDto.cs:16` |
| `LastUpdatedUtc` | `DATETIME2 NOT NULL` `[declared]` | `LastUpdatedUtc` | `DateTime` | No | `ApplicationEntity.sql:9`, `ApplicationSummaryDto.cs:17` |
| *(computed in controller)* | n/a | `IsStalledFlag` | `bool` | No | `ApplicationSummaryDto.cs:18`, `OnboardingController.cs:29` |

---

## 3. Logic
- **Stalled Application Rule** `[inferred]` (`OnboardingController.cs:16,29`):
  - Expression: `app.CurrentStage == "Underwriting" && app.LastUpdatedUtc < DateTime.UtcNow.AddDays(-5)`
  - Threshold: hardcoded 5 days (`AddDays(-5)`), not configurable.
  - Stage match: exact, case-sensitive string `"Underwriting"`.
  - **Disagreement flagged:** The comment on `OnboardingController.cs:15` states *"Applications sitting in 'Underwriting' for > 5 days are flagged as stalled"*, but the code checks `LastUpdatedUtc`, not stage-entry time. Any update to the row resets the 5-day clock even if the application stays in Underwriting.
- **Sort Parameter Ignored** `[inferred]` (`OnboardingController.cs:13,18-32`):
  - `sortBy` defaults to `"SubmittedDate"`, but `_repository.QueryApplications()` applies no ordering.
  - **Disagreement flagged:** `OnboardingQueueGrid.tsx:10` marks `ApplicationId` (`col1`) with `isSorted: true`, which does not match either the API default (`SubmittedDate`) or the unsorted repository order.
- **No Filtering** `[inferred]` (`OnboardingController.cs:18-32`): returns all applications with no stage, date, or underwriter filters.

---

## 4. Data & Read/Write Matrix
- **Table:** `dbo.OnboardingApplications` `[declared]` (`ApplicationEntity.sql:1-10`)
- **Indexes:**
  - Primary Key: `ApplicationId` `[declared]` (`ApplicationEntity.sql:2`)
  - `IX_OnboardingApplications_SubmittedDate` on `(SubmittedDate)` `[declared]` (`ApplicationEntity.sql:12`)
  - `IX_OnboardingApplications_CurrentStage` on `(CurrentStage)` `[declared]` (`ApplicationEntity.sql:13`)
- **Unindexed columns:** `ClientName`, `AssignedUnderwriter`, `CountryCode`, `CreditScoreTier`, `LastUpdatedUtc`.

### Column-Level Read/Write Matrix
| Table.Column | Readers | Writers |
|---|---|---|
| `dbo.OnboardingApplications.ApplicationId` | `OnboardingController.GetApplications` (`OnboardingController.cs:21`) | *(none in sample repo)* |
| `dbo.OnboardingApplications.ClientName` | `OnboardingController.GetApplications` (`OnboardingController.cs:22`) | *(none in sample repo)* |
| `dbo.OnboardingApplications.SubmittedDate` | `OnboardingController.GetApplications` (`OnboardingController.cs:23`) | *(none in sample repo)* |
| `dbo.OnboardingApplications.CurrentStage` | `OnboardingController.GetApplications` (`OnboardingController.cs:24,29`) | *(none in sample repo)* |
| `dbo.OnboardingApplications.AssignedUnderwriter` | `OnboardingController.GetApplications` (`OnboardingController.cs:25`) | *(none in sample repo)* |
| `dbo.OnboardingApplications.CountryCode` | `OnboardingController.GetApplications` (`OnboardingController.cs:26`) | *(none in sample repo)* |
| `dbo.OnboardingApplications.CreditScoreTier` | `OnboardingController.GetApplications` (`OnboardingController.cs:27`) | *(none in sample repo)* |
| `dbo.OnboardingApplications.LastUpdatedUtc` | `OnboardingController.GetApplications` (`OnboardingController.cs:28-29`) | *(none in sample repo)* |

---

## 5. Integrations
None present in `pov-sample-repo`.

---

## 6. Constraints
- **Max visible columns:** 7 before horizontal scroll (5 used, **2 free**) `[inferred]` (`OnboardingQueueGrid.tsx:6`, also `constraintOverrides.maxVisibleColumnsBeforeHorizontalScroll: 7`).
- **Fixed layout & clipping:** `.fixed-grid-container` has `maxWidth: '1024px'` and `overflowX: 'hidden'` — excess width is **clipped**, not scrolled (`OnboardingQueueGrid.tsx:18`). Current 5 columns sum to 800px max width before cell padding.
- **Indexed-only server-side sorting:** Only `ApplicationId`, `SubmittedDate`, and `CurrentStage` are indexed (`OnboardingQueueGrid.tsx:7`, `ApplicationEntity.sql:2,12-13`, also `constraintOverrides.serverSideSortIndexedOnly: true`). `IsStalledFlag` is computed and `LastUpdatedUtc` is unindexed.
- **No pagination:** `GetApplications` returns the full result set via `ToList()` (`OnboardingController.cs:32`).
- **No UI sort/render handlers:** No column defines `onColumnClick` or `onRender` (`OnboardingQueueGrid.tsx:9-15`).

---

## 7. Cross-Cutting
- **Authorization / Roles:** None declared in `OnboardingController.cs` or `OnboardingQueueGrid.tsx` `[inferred]`.
- **Configuration / Feature Flags:** None present in `pov-sample-repo`.

---

## 8. Excluded Boundaries
None configured for `pov-sample-repo`.

---

## 9. Unverified
- **0 unverified identifiers** (all referenced components, properties, endpoints, tables, and indexes were verified against source files).
- **Missing facts in sample repo (for Clara to track as open questions when relevant):**
  - `_repository` implementation (`OnboardingController.cs:18`) is not present in `pov-sample-repo`, so write paths and default repository ordering cannot be verified.
  - No authentication/role model is present in `pov-sample-repo`.
