# System Map: Tavro (`TavroOrg/tavro`)

> Distilled by **SPEC v2.0** (Map Mode) for **Clara**.
> **Source:** GitHub `github.com/TavroOrg/tavro` @ `main`
> **Commit:** `ba030b2`
> **Distilled on:** 2026-12-09
> **Scope:** Full repository (517 files; 119 `.py`, 166 `.ts`/`.tsx`, 71 `.sql`; no `.stratidaignore` or `scope.exclude` configured)
> **Companion files:** `context/index.json`, `context/data/schema.md`, `context/integrations/tavro-integrations.md`

---

## 1. Detected Stack & System Topology
Tavro is an **AI Governance, Agent Catalog, Digital Twin Blueprint & Risk Assessment** platform built on **Python (FastAPI + Temporal + CrewAI + FastMCP) + React/TypeScript (Vite + Tailwind) + PostgreSQL 16 (`pgvector` + Apache AGE) + ZITADEL IAM + DataHub**.

> **Config note:** `stratida-discovery.config.json` `include` globs currently target `.NET/React/SQL` (`**/*.cs`, `**/*.csproj`, `**/*.sln`). Python files (`**/*.py`) were included in this Map pass because Tavro's backend is Python; add `**/*.py` to `distillerSource.include` for future incremental refreshes.

### Runtime Services (`docker-compose.yml`)
| Service | Stack / Image | Host:Container Port | Role | Citation |
|---|---|---|---|---|
| `tavro-app` | React 18 + Vite + Nginx | `9000:80` | Main Tavro Portal SPA | `docker-compose.yml:241-274`, `tavro_app/package.json:19` |
| `tavro-admin` | React 18 + FastAPI | `7000:7000` | Admin Portal (connectors, lookups, infra, logs) | `docker-compose.yml:195-238`, `tavro_admin/package.json:15` |
| `tavro-api` | FastAPI + Uvicorn + Temporal Workers | `8000:8000` | Unified REST API + embedded Temporal workers | `docker-compose.yml:79-163`, `tavro_api/main.py:7,58-127` |
| `copilot-sdk` | Node 24 + Express + `@github/copilot-sdk` | `4001:4000` | Chat/Spark SSE proxy & LLM/MCP bridge | `docker-compose.yml:165-192`, `tavro_app/copilot-server/server.js:75` |
| `risk-mcp-server` | Starlette + FastMCP | `9001:9001` | 48-tool MCP server (`/zitadel/mcp`, `/google/mcp`) | `docker-compose.yml:528-593`, `mcp_server/server.py:3708-3743` |
| `risk-temporal` | Temporal dev server | `7233:7233`, `8233:8233` | Workflow engine (`risk-classification-queue`, enterprise `audit-assessment-queue`) | `docker-compose.yml:63-76`, `tavro_api/main.py:61,90-127` |
| `tavro-postgres` | PostgreSQL 16 + `pgvector` 0.7.0 + Apache AGE | `5433:5432` | Primary relational, vector & property-graph DB (`twin_graph`) | `docker-compose.yml:15-45`, `Dockerfile.postgres.oss:1-53` |
| `zitadel-api` + `zitadel-login` + `proxy` | ZITADEL v4.13.0 + Traefik v3.6.8 | `8080:80` | OIDC / PKCE IAM provider & branded Login v2 UI | `docker-compose.yml:276-504` |
| `risk-worker` / `risk-sample-loader` / `risk-connector` | Python CLI (`Dockerfile.worker`) | — | Batch ingestion (`worker.py`) & connectors (`run_connectors.py`) | `docker-compose.yml:596-658` |
| `datahub-vector-ingest` + DataHub stack | FastEmbed ONNX + DataHub GMS/UI/Kafka/ES/MySQL | `18080:8080`, `9002:9002` | Vector RAG (`twin.datahub_context`) + metadata catalog | `docker-compose.yml:3-4,48-60`, `datahub/docker-compose.datahub.yml:51-117` |

**OSS vs. Enterprise (`BUILD_MODE`):** Controlled by `BUILD_MODE` (`oss` default vs. `enterprise`). Enterprise overlays `compliance`, `compliance_research`, and `audit` API routers (`tavro_api/main.py:190-198`), enterprise UI routes (`Dockerfile.app.enterprise:13`), enterprise MCP compliance tools (`mcp_server/server.py:3569-3576`), and `enterprise/sql/` (`Dockerfile.postgres.enterprise:65`). In OSS mode, `/api/v1/compliance` and `/api/v1/audit` return HTTP `402` (`tavro_api/api/routers/govern_stub.py:12-32`).

---

## 2. Module Inventory
| Module | Root Path(s) | Primary Surface / Entry Point | Primary Data / Integrations |
|---|---|---|---|
| **Main Portal UI** | `tavro_app/` | 27 routes (`tavro_app/src/App.tsx:403-479`) | Calls `/api/v1/*`, `/copilot-api/*`, `VITE_MCP_URL` |
| **Admin Portal** | `tavro_admin/` | 10 routes (`tavro_admin/src/App.tsx:39-68`) | Calls `/api/v1/admin/*`, `/api/v1/docker-logs/*` |
| **Copilot Proxy** | `tavro_app/copilot-server/` | 9 Express endpoints (`server.js:417-1286`) | GitHub Copilot SDK, OpenAI/Azure/Anthropic/Gemini, internal MCP |
| **Unified API** | `tavro_api/` | 23 router groups (`tavro_api/main.py:178-225`) | Reads/writes `core.*`, `twin.*`, `curated.*`, `risk_management.*`, `public.*` |
| **Risk & Workflow Engine** | `services/` | `RiskManagerWorkflow` (`services/workflow/workflow.py:22`) + standalone `services/app.py` | CrewAI (`claude-sonnet-4-6`), CVSS 4.0, AARS, Temporal, Postgres |
| **MCP Server** | `mcp_server/`, `tavro_library/` | 48 `@core.tool` definitions (`mcp_server/server.py:216-3554`) | Calls `tavro-api` + direct Postgres via `AgentMetadataExporter`, logs to `raw.run_time_logs` |
| **Batch Ingestion & Connectors** | `worker.py`, `run_connectors.py`, `catalog_connector/` | 21-step `process_card()` + 10 connectors | Upserts 20+ `core.*` tables, dispatches `/api/v1/risk/classify-risk` |
| **DataHub & Vector RAG** | `datahub/` | `ingest_datahub_vectors.py`, `ingest_industry_templates.py` | Writes `twin.datahub_context` (384-dim HNSW), emits to DataHub GMS |
| **PostgreSQL Schema** | `sql/`, `audit_db/` | 68 tables across 6 schemas + `twin_graph` | See [context/data/schema.md](file:///Users/sanjeevmvarma/Documents/stratida/stratida-discovery-plugin/context/data/schema.md) |

---

## 3. Surfaces (UI Routes)
- **`tavro_app/` (`tavro_app/src/App.tsx:403-479`):**
  - *Public:* `/login`, `/auth/callback`, `/google/auth/callback`, `/help/user-guide`.
  - *Core Protected (`PrivateRoute`):* `/` (`HomePage`), `/catalog` (`Dashboard` — Agents), `/agents/new`, `/agent/:id`, `/use-cases`, `/use-cases/new`, `/use-case/:id`, `/insights`, `/settings`, `/blueprint`, `/blueprint/setup`, `/playground`, `/applications` (+ `/new`, `/:id`), `/processes` (+ `/new`, `/:id`), `/ai-models` (+ `/new`, `/:id`), `/integrations` (+ `/new`, `/:id`), `/issues/:id`, `/spark`.
  - *Enterprise-Gated (`EnterpriseGate` via `GET /api/v1/enterprise/status`):* `/compliance` (+ `/new`, `/:id`), `/audit` (+ `/:runId`), `/guardrails`, `/issues`, `/agent-evals`, `/roadmap`. *(Note: `/issues/:id` at `App.tsx:472` is **not** wrapped in `EnterpriseGate`, unlike `/issues` at `:456`.)*
- **`tavro_admin/` (`tavro_admin/src/App.tsx:39-68`):**
  - *Public:* `/login`, `/auth/callback`.
  - *Admin-Protected (`AdminRoute` + `GET /api/v1/admin/me` `portal_admin` role check):* `/`, `/company`, `/connectors`, `/container-logs`, `/settings`, `/company-preferences`, `/reference-tables`, `/infrastructure`, `/help/user-guide`.

---

## 4. Contracts (API Router Groups)
All registered in `tavro_api/main.py:178-225` (detail per feature available via SPEC Feature mode):
- **Catalog & Core Entities:** `/api/v1/agents` (`agents.py`, `agent_upload.py`), `/api/v1/ai-models` (`ai_models.py`), `/api/v1/use-cases` (`use_cases.py`, `use_case_upload.py`), `/api/v1/applications`, `/api/v1/processes`, `/api/v1/integrations` (`business_relations.py`).
- **Digital Twin & Graph:** `/api/v1/companies`, `/api/v1/dim-types`, `/api/v1/dim-nodes`, `/api/v1/dim-edges`, `/api/v1/source-refs`, `/api/v1/graph` (`company/{id}`, `node/{id}/neighbourhood`, `node/{id}/paths`), `/api/v1/blueprint`.
- **AI Workflows & Insights:** `/api/v1/risk` (`classify-risk`, `workflows`, `risk-summary`), `/api/v1/insights/summary`, `/api/v1/spark` (ideas + streaming generation + convert), `/api/v1/playground` (sessions + observations), `/api/v1/datahub-context/search`.
- **Codegen, Deploy & Utility:** `/api/v1/claude-run`, `/api/v1/azure-deploy`, `/api/v1/drive/import`, `/api/v1/chat-attachments` (20 MB limit), `/api/v1/lookup-values`, `/api/v1/docker-logs` (SSE), `/api/v1/enterprise/status`, `/health`.
- **Enterprise Stub / Govern:** `/api/v1/compliance`, `/api/v1/audit` (`govern_stub.py` returns 402 in OSS).

---

## 5. Logic, Hardcoded Rules & Flagged Disagreements
- **AARS 10-Factor Score:** Each factor strictly in `{0.0, 0.5, 1.0}` (sum `0–10`); missing metadata penalized with `1.0` (`services/risk_agents/aars_risk_evaluation.py:7,36-41,300-308`).
- **EU AI Act Regulatory Score:** `"Prohibited" -> 10.0`, `"High Risk" -> 7.0`, all others -> `1.0` (`services/db/db_functions.py:125-131`).
- **AIVSS & Blended Risk:** `aivss_score = round(((cvss_score + aars_score) / 2), 4)` (`db_functions.py:601`); `blended_risk_score = round(0.8 * aivss_score + 0.2 * regulatory_risk_score, 2)` (`db_functions.py:1038,1678`).
- **FLAGGED DISAGREEMENT — Risk Tier Thresholds:**
  - `services/db/db_functions.py:134-144` (`_blended_risk_class`, `_aivss_class`): `>= 7 -> High`, `>= 3 -> Medium`, `< 3 -> Low` (no Critical tier).
  - `services/db/db_functions.py:1117-1124` (`_art_from_are`): `>= 9.0 -> Critical`, `>= 7.0 -> High`, `>= 3.0 -> Medium`, `< 3.0 -> Low`.
  - `tavro_api/api/routers/insights.py:84-91` (`_risk_class`): `>= 8 -> critical`, `>= 6 -> high`, `>= 3 -> medium`, `< 3 -> low` (6 vs. 7 boundary mismatch!).
- **FLAGGED DISAGREEMENT — Docs vs. Code:**
  - `README.md:90,108-115` references `config.yaml.example` / `config.yaml`, which do not exist (config is `.env`).
  - `env_sample.txt:226` says DataHub is optional via `--profile datahub`, but `docker-compose.yml:3-4` includes `datahub/docker-compose.datahub.yml` unconditionally with no `profiles:` keys.
  - `env_sample.txt:54` sets `mcp_port=9000`, whereas `docker-compose.yml:541,550` uses `9001` (`9000` is `tavro-app`).
  - `AICT_ENABLED` fallback default is `"false"` in `catalog_connector/aict_outbound.py:35` vs. `"true"` in `catalog_connector/aict_outbound_connector.py:44`.

---

## 6. Constraints
- **Fixed-track CSS Grid tables (`overflow-hidden`, no horizontal scroll):**
  - Agents (`AgentCatalog.tsx:140-141,161`): 7 tracks.
  - Use Cases (`UseCaseCatalog.tsx:366-367,394`): **11 fixed tracks** (high clipping risk if more columns are added).
  - Applications (`BusinessApplicationsPage.tsx:305`), AI Models (`AiModelsPage.tsx:224`): 7 tracks.
  - Processes (`BusinessProcessesPage.tsx:341`), Integrations (`IntegrationsPage.tsx:288`): 8 tracks.
  - Content container capped at `max-w-[1600px]` (`Layout.tsx:647`).
- **Client-side pagination after full batch-fetch:** Frontend calls `fetchAllPages` in batches of `100` (`fetchAllPages.ts:13,52`) or `200` (`blueprintApi.ts:101`) to load **all** records into browser memory, then slices `PAGE_SIZE = 10` client-side (`Dashboard.tsx:14`, `UseCasePage.tsx:12`, etc.). No server-side sorting params are sent by the frontend.
- **Session timeout:** 30 min inactivity timeout, 5 min warning (`tavro_app/src/services/auth.ts:30-31`).
- **Payload & upload limits:** `copilot-server` 2 MB JSON limit + 10 min in-memory SSE cache (`server.js:85,96`); chat attachments 20 MB (`chat_attachments.py:25`).

---

## 7. Cross-Cutting (Auth, RBAC & Multi-Tenancy)
- **ZITADEL OIDC + PKCE:** Frontend (`tavro_app`) and Admin (`tavro_admin`) authenticate via ZITADEL (`iam/configure-zitadel-app.mjs:20-46`) and attach `Authorization: Bearer` + `x-tenant-id`. Admin enforces `portal_admin` role via `GET /api/v1/admin/me` (`tavro_admin/src/pages/AuthCallback.tsx:112-123`).
- **CRITICAL SECURITY FINDING — No JWT/RBAC Middleware on `tavro_api`:** `tavro_api/main.py` has **no** Bearer/JWT verification or RBAC middleware, and CORS is wide open (`allow_origins=["*"]`, `allow_credentials=True`, `tavro_api/main.py:149-155`). By contrast, `risk-mcp-server` (`mcp_server/zitadel_provider.py:84-475`) actively validates ZITADEL tokens and resolves `tenant_id` from upstream org claims.
- **Inconsistent `x-tenant-id` Enforcement:** Strictly required on `companies`, `dim_nodes`, `dim_edges`, `graph`, `agents`, `insights`; optional/fallback on `ai_models`, `use_cases`, `spark`, `risk`, `lookup_values`, `business_relations`; **not checked** on `dim_types`, `source_refs`, `blueprint`, `datahub_context`, `playground`, `docker_logs`, `claude_run`, `azure_deploy`, `chat_attachments`.
- **PostgreSQL RLS:** Enabled on `twin.dim_node`, `twin.dim_edge`, `twin.source_ref`, and `twin.context_log` (`sql/tavro_setup_all.sql:266-269`), but not on `core.*` tables.

---

## 8. Excluded Boundaries
None configured (`distillerSource.scope.exclude` and `excludeProjects` are empty, and no `.stratidaignore` exists in `TavroOrg/tavro`).

---

## 9. Unverified & Risks Found During Distillation
- **0 unverified identifiers** across all reported routes, routers, tables, services, and tools.
- **Broken import in root `catalog_connector/`:** `catalog_connector/connector/__init__.py:9` imports `.agent365_inbound_connector`, which does not exist in `catalog_connector/connector/` (only in `tavro_admin/catalog_connector/connector/`). Running `run_connectors.py` will raise `ModuleNotFoundError`.
- **SQL string interpolation in `worker.py`:** `worker.py:86-89` builds SQL via `_sq()` string escaping rather than bound parameters (possible injection/quoting risk and harder static write tracing).
- **Schema drift in `audit_db/`:** `audit_db/move_or_copy_company_and_its_artificat_to_another_tenant.sql:264,360,473-477` references `twin.company.region`, which does not exist in `sql/tavro_setup_all.sql:76-84`.
- **No-op trigger:** `trg_populate_tenant_tables` on `core.tables` (`sql/core/zz_agent_upsert_unique_indexes.sql:444-445`) invokes `core.populate_tenant_from_agent()`, which only handles `TG_TABLE_NAME = 'agent_tools'`.
- **Enterprise code not present in OSS repo:** `enterprise/` overlays referenced by `Dockerfile.*.enterprise` are external (`additional_contexts: enterprise=../enterprise`) and cannot be verified from this public repo.
