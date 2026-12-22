# Product Requirements Document: SPEC Full-Stack Distillation (v2.0)

> **Scenario ID:** Q12-005
> **Author:** Clara (Proxy PM Discovery Agent)
> **Sources of truth:** `skills/code-distiller/SKILL.md`, `rules/AGENTS.md`, `stratida-discovery.config.json` (plugin v1.2.0), and the SPEC expansion recommendations discussed on 2026-12-09
> **Discovery method:** `clara-grill` interview (4 rounds, 20 decisions)
> **Status:** Draft, ready for engineering review

---

- **Business Objective & User Persona:**
  - **Personas:**
    - **Stratida discovery consultants**, who point SPEC at a customer's codebase and run Clara sessions with stakeholders.
    - **Customer engineering leads**, who mark legacy or out-of-scope areas of their repo.
    - **Clara herself**, as the consumer of SPEC's output.
  - **Objective:** Move SPEC from distilling one pattern (a React grid, a C# DTO and a SQL table) to distilling **medium to large, single-repo .NET + React + SQL Server systems** across **front end, back end, integration and data**. The output must be reliable enough for Clara to ground every statement in it. Legacy areas must be excludable without hiding where they still touch in-scope code.
  - **Why now:** Q12-004 hit two blocking questions (*what updates `LastUpdatedUtc`?* and *is there a role check?*) that the current spec format couldn't answer. A full-stack distillation with a matrix of who reads and writes each column would answer both from evidence.

- **Confirmed Functional Requirements:**

  **Phase 1: Foundation**
  - **FR-1: Standard layered spec format.** Every spec uses the layers **Surface, Contract, Logic, Data, Constraints and Cross-cutting**, plus the **field lineage table** (DB → contract → surface).
    - *AC-1.1:* Every fact carries a **`file:line` citation**.
    - *AC-1.2:* Every Markdown spec has a **machine-readable JSON copy** next to it, with the same facts and citations.
  - **FR-2: Check step and the Unverified section.** After drafting, SPEC checks that every named identifier (field, endpoint, table, procedure, rule) exists in the source.
    - *AC-2.1:* Identifiers that can't be found are **moved to an "Unverified" section**. They aren't deleted, and the run doesn't stop.
    - *AC-2.2:* SPEC's summary reports how many items are unverified.
  - **FR-3: Scoping and exclusions in two places.** Exclusions can be declared in `distillerSource.scope` in the config **and** in an optional `.stratidaignore` file (gitignore syntax) at the root of the customer repo. The **combined** list applies.
    - *AC-3.1:* `scope.excludeProjects` accepts .NET project-name patterns, resolved through the `.sln` file.
    - *AC-3.2:* Each exclusion can include a `reason`, and the reason is shown in the spec.
  - **FR-4: Boundary mode by default.** Excluded code defaults to `mode: "boundary"`. SPEC doesn't document its internals, but **records every place in-scope code touches it**: shared tables, called endpoints, message topics. `mode: "ignore"` is available as an opt-in.
  - **FR-5: Constraints found in code, plus overrides.** SPEC finds constraints in the code (column limits, clipping containers, indexed-only sorting, paging). `gridConstraints` is renamed to **`constraintOverrides`**, keeping the current values (`maxVisibleColumnsBeforeHorizontalScroll: 7`, `serverSideSortIndexedOnly: true`). Clara checks both.
  - **FR-6: Test repos with expected specs.** Keep `pov-sample-repo` and add a **made-up, richer .NET + React + SQL test repo**, each with an expected spec. The richer repo includes:
    - a stored procedure;
    - EF migrations and a `ModelSnapshot`;
    - a `SaveChanges` interceptor that updates `LastUpdatedUtc`;
    - an `[Authorize]` policy;
    - a message consumer and a Hangfire job;
    - an excluded legacy folder that still writes to a shared table.

    Both live under `tests/fixtures/`.
  - **FR-7: Re-distill the existing spec.** `context/onboarding-architecture-spec.md` is re-distilled from `pov-sample-repo` in the new format. Q12-003 and Q12-004 stay as they are.

  **Phase 2: Depth**
  - **FR-8: One SPEC skill with layer guides.** SPEC stays **one skill**. It detects the stack from project files and loads only the guides it needs from `skills/code-distiller/references/`:
    - `react.md`: routes, grids and tables, how data is fetched, generated clients, permission checks on screen.
    - `aspnet-core.md`: controllers and minimal APIs, DTOs, AutoMapper profiles, computed properties, MediatR handlers, validators, `[Authorize]`.
    - `ef-core-and-sql.md`: `DbContext`, entity configuration, `ModelSnapshot`, migrations, `HasIndex`, tables, stored procedures, views, triggers.
    - `integration-dotnet.md`: typed and Refit HTTP clients, message buses, background jobs (Hangfire, Quartz, `IHostedService`), webhooks, SignalR, `appsettings*.json`, feature flags.
  - **FR-9: Who-reads-and-writes matrix.** `context/data/schema.md` lists every reader and writer **for each column** on in-scope tables, and **for each table** where excluded code touches it. Readers and writers include screens, endpoints, stored procedures, triggers, jobs, EF interceptors and legacy projects.
  - **FR-10: Declared versus inferred facts.** Each fact is marked **declared** (from a committed `swagger.json`, `*ModelSnapshot.cs`, `.sqlproj` or migrations) or **inferred** (read from code).
    - *AC-10.1:* When they disagree, the declared value is recorded as the fact and the **disagreement is flagged** next to it.

  **Phase 3: Scale**
  - **FR-11: System map and feature modes.**
    - **Map mode** always produces `context/_index.md` + `index.json`, covering projects and their dependencies, routes, endpoints, tables, stored procedures, message topics, jobs and excluded areas.
    - **Feature mode** produces `context/features/<feature>.md` when someone asks for it.
    - Integrations are documented in `context/integrations/<name>.md`.
  - **FR-12: Modules.** By default, a module is a **.NET project plus the React route group that calls it**. The grouping can be overridden with `scope.modules`.
  - **FR-13: Refresh only what changed.** Refresh compares the commit recorded in each spec's provenance header with the current commit (`git diff --name-only`) and re-distills **only the modules affected**. A **full refresh** happens on request, when the source isn't a Git repository, or when `scope` changes.
  - **FR-14: Splitting map mode across subagents.** Map mode **runs one subagent per module** and finishes with a lineage step that joins the results. Feature mode runs as a single agent unless the feature spans several modules.

  **Phase 4: Clara**
  - **FR-15: Six change types.** Clara's labels expand to: **UI-Only Pass-Through**, **Derived Logic**, **API-Only / Contract**, **Integration**, **Data-Only**, **Net-New Full-Stack**. The existing labels keep their meaning.
  - **FR-16: New interview branches.** `clara-grill` adds branches for **integration** (consumers, contract versioning, retries, idempotency) and **data** (migration, backfill, who writes the data).
  - **FR-17: General terms.** `rules/AGENTS.md` uses **surface, contract and store**, keeping grid and DTO as examples.
  - **FR-18: Clara asks for detailed specs.** When the system map doesn't have enough detail during an interview, Clara asks SPEC for a feature spec **automatically for local sources** (and tells the user), but **asks for approval first for GitHub sources**, because those need network access and may need credentials.

  **Release**
  - **FR-19: Version 2.0.0.** Ships as **2.0.0** in `plugin.json` and the config. SPEC still accepts the old `gridConstraints` key for one major version and warns when it sees it. A migration note is included.

  **Acceptance criteria on the richer test repo (FR-6)**
  - *AC-R1:* **No unverified names among the reported facts.** Every listed fact can be found in the source.
  - *AC-R2:* The who-reads-and-writes matrix finds **every planted writer** of `LastUpdatedUtc`: the interceptor, the stored procedure and the legacy boundary.
  - *AC-R3:* The legacy boundary crossing is **reported without documenting the legacy code itself**.
  - *AC-R4:* The `[Authorize]` policy appears under **Cross-cutting**.
  - *AC-R5:* After a single-file edit, refresh mode re-distills **only the affected module**.

- **Codebase Grounding & Technical Impact Assessment:**
  - **Scope Classification:** Using the **new** labels (FR-15), this is a **Net-New Full-Stack**-sized change *to the plugin*. It adds new output structures, a breaking config change, new skills content and a workflow. *(The current labels describe product changes, not plugin changes, so this classification is by analogy.)*
  - **Plugin "UI" layer (what the user sees: skill commands and outputs):**
    - `skills/code-distiller/SKILL.md`: restructured into stack detection → scope → mode (map, feature, refresh) → distill → check → write, with layer guides loaded as needed.
    - New `skills/code-distiller/references/`: four guides (FR-8).
    - `skills/clara-grill/SKILL.md`: new integration and data branches, plus the "request a detailed spec" action in Step 1.
    - `skills/clara-discovery/SKILL.md`: the requirements-document template's Scope Classification field lists the 6 labels.
  - **Plugin "API / contract" layer (config and output contracts):**
    - `stratida-discovery.config.json`: new `distillerSource.scope` (`exclude[]` with `path`, `reason` and `mode`; `excludeProjects[]`; `modules[]`). `gridConstraints` becomes `constraintOverrides`, with temporary support for the old key.
    - New repo-side contract: `.stratidaignore` (gitignore syntax, read-only to SPEC).
    - New output contract: a JSON copy for each spec, plus `context/_index.md`, `index.json`, `features/`, `integrations/` and `data/schema.md`.
    - `rules/AGENTS.md`: 6 labels, general terms, and a reference to `constraintOverrides` instead of `gridConstraints`.
  - **Plugin "data" layer (stored artifacts):**
    - `context/` grows into a structured tree. `context/onboarding-architecture-spec.md` is re-distilled (FR-7).
    - New `tests/fixtures/` with two test repos and their expected specs.
    - `artifacts/`: no change. Q12-003 and Q12-004 stay valid.
  - **Existing Business Rules Impacted:**
    - **Shared Clara rules** (`rules/AGENTS.md`): the scope labels go from 3 to 6, and the constraints check refers to `constraintOverrides`.
    - **SPEC output rules** (`code-distiller` Steps 3–4): the 6 grid sections are replaced by the layered format, and the provenance header is kept.
    - **Credential Safety Rules** (`code-distiller` Step 2): **unchanged**, and still apply to every GitHub fetch, including ones Clara triggers (FR-18).
    - **Single-file update rule** (no duplicate versions): unchanged. It extends to every file in the new `context/` tree.

- **Open Questions:**
  - **What is the schema of the JSON copy** (field names, how citations are written, how versions are handled)? Clara and the expected-spec comparison both depend on it. — **Priority:** P1 (high); **Resolve:** Before implementation
  - **How should SPEC's output be compared with the expected specs:** exact match, matching on key facts, or a semantic or LLM-based comparison? LLM output varies from run to run. — **Priority:** P1 (high); **Resolve:** Before implementation
  - **How many modules should trigger splitting map mode across subagents** (FR-14), and what's the context budget for each subagent? To be tuned on the richer test repo. — **Priority:** P2 (medium); **Resolve:** During implementation
  - **How should React routes be matched to endpoints when no generated client exists** (for example, string-built URLs or wrappers around axios)? This affects FR-12 module grouping and lineage. — **Priority:** P1 (high); **Resolve:** During implementation
  - **What exactly does `.stratidaignore` support:** negation patterns (`!path`), and what happens when it conflicts with config `scope` entries that use different modes? — **Priority:** P2 (medium); **Resolve:** During implementation
  - **Which secret patterns should be hidden** (connection strings, keys in `appsettings*.json`), and how are they shown in specs? — **Priority:** P1 (high); **Resolve:** During implementation
  - **How should Clara present Unverified items and flagged disagreements** to stakeholders: as open questions automatically, or only when they affect the request? — **Priority:** P2 (medium); **Resolve:** Before release
  - **When does support for `gridConstraints` end** (which version removes it)? — **Priority:** P3 (low); **Resolve:** Post-release

- **Risks:**
  - **Missed readers and writers from dynamic code.** *Likelihood: Medium / Impact: High.* Dynamic SQL in stored procedures, reflection, raw `ExecuteSqlRaw` strings and ORM conventions can hide writers, so the matrix might look complete when it isn't. *Mitigation:* SPEC flags dynamic-SQL and reflection sites as "possible unlisted writers" in the Unverified section. The richer test repo includes at least one dynamic-SQL case.
  - **Output varies between runs.** *Likelihood: High / Impact: Medium.* LLM distillation isn't fully deterministic, which makes comparison with expected specs fragile. *Mitigation:* the JSON copy as the comparison target, comparison on key facts (see Open Questions), and stable ordering rules in the output.
  - **Context limits on large repos.** *Likelihood: Medium / Impact: Medium.* Even per module, large projects may exceed what one agent can hold. *Mitigation:* map mode lists only names and signatures, and depth comes from feature mode on request. Splitting threshold and budgets are tuned on the test repo.
  - **Boundary mode exposes legacy details.** *Likelihood: Low / Impact: Medium.* Recording touchpoints could drift into documenting legacy code. *Mitigation:* AC-R3, and boundary entries limited to the touchpoint (table, endpoint or topic name) plus the excluded area's name and reason.
  - **Clara triggers network use.** *Likelihood: Low / Impact: Medium.* Automatic requests could start unexpected GitHub fetches. *Mitigation:* FR-18 always asks for approval for GitHub, and the existing Credential Safety Rules apply.
  - **Too much in one release.** *Likelihood: Medium / Impact: Medium.* 19 requirements over 4 phases. *Mitigation:* each phase is releasable on its own. Phase 1 alone already improves reliability.

- **Considerations:**
  - **Release order:** Phase 1 → 2 → 3 → 4. The test repos come first so every later phase can be tested. Clara changes come last because they use facts the earlier phases produce.
  - **Backward compatibility:** the old config key keeps working for one version, the existing labels keep their meaning, and Q12-003 and Q12-004 need no edits. Their "Source of truth" line may optionally point to the re-distilled spec.
  - **Read-only trust story:** SPEC never changes customer repos, including `.stratidaignore`, which customers own. That keeps engagements simple.
  - **Room to grow:** the layer-guide structure lets other stacks (Angular, Java, Python) be added later as new guide files, without restructuring SPEC.
  - **Cost and time:** map mode split across subagents uses more compute per run. Refreshing only what changed keeps repeat runs cheap.
  - **The installed plugin is a link** to this project folder (`~/.gemini/config/plugins/stratida-discovery-plugin`), so changes take effect immediately. A branch or copy is advisable while Phase 1 is in development.

- **Out of Scope:**
  - Reading the live database schema.
  - MCP code-search or language-server tools.
  - Stacks other than .NET + React + SQL Server (the structure allows them later).
  - Runtime, telemetry or log analysis.
  - SPEC changing customer repos in any way, including writing `.stratidaignore`.
  - Systems spread across several repos, with lineage joined across them (customers use single repos).
  - Changes to Q12-003 or Q12-004 requirements beyond an optional "Source of truth" update.
