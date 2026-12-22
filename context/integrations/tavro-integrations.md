# Integrations, MCP, Workflows & Connectors: Tavro (`TavroOrg/tavro`)

> Distilled by **SPEC v2.0** for **Clara**.
> **Source:** GitHub `github.com/TavroOrg/tavro` @ `main` (commit `ba030b2`)
> **Distilled on:** 2026-12-09
> **Secret handling:** All secret values in `env_sample.txt` and `docker-compose.yml` are omitted/redacted; only env var names and non-secret endpoints are recorded.

---

## 1. Temporal Workflows (`services/workflow/workflow.py`)
- **Task Queues (embedded workers in `tavro_api/main.py:58-127`):**
  - `risk-classification-queue`: `RiskManagerWorkflow` + 12 activities (`services/workflow/workflow.py:22-152`, `services/activity/activities.py:20-159`). Retry policy: `initial_interval=2s`, `maximum_interval=30s`, `maximum_attempts=3` (`workflow.py:26-30`); 10–20 min activity timeouts.
  - `audit-assessment-queue` *(Enterprise only, `BUILD_MODE=enterprise`)*: `AuditWorkflow` + 3 activities (`tavro_api/main.py:61,90-127`).
- **Pipeline stages:** EU AI Act classification → AARS 10-factor evaluation → DB insert → CVSS 4.0 OWASP scoring → AIVSS/Blended Risk calculation → `core.agent_risk_assessments` insert → executive summary → data sensitivity flags → `curated.agent_360` refresh → JSON agent card export → optional ServiceNow AICT outbound sync.

## 2. FastMCP Server (`mcp_server/server.py`)
- **Endpoints (`:3708-3743`):** `GET /health`, `/zitadel/mcp` (`MultiAuth`: `ZitadelProvider` OIDCProxy + `TavroZitadelTokenVerifier`), `/google/mcp` (`GoogleProvider`). Port `9001` in Compose.
- **Auth & Tenant Isolation (`mcp_server/zitadel_provider.py:84-475`):** Validates ZITADEL tokens via `/userinfo`, enforces optional `MCP_REQUIRE_USER_APPROVAL=true` against `tavro_requests` (`tavro_library/users.py:48-64`), and derives `tenant_id` exclusively from upstream ZITADEL org claims.
- **Tools (48 OSS `@core.tool` definitions; 0 resources/prompts):** Covers Agents & Risk (6), AI Use Cases (5), Spark Ideas (2), Companies (5), Blueprint (3), Dim Graph Nodes/Edges/Types (12), Applications (5), Processes (5), Integrations (5), plus Enterprise Compliance tools when `BUILD_MODE=enterprise` (`:3569-3576`).
- **Audit side-effect:** Every tool call writes to `raw.run_time_logs` (`:190-213`).

## 3. Copilot & LLM Proxy (`tavro_app/copilot-server/server.js`)
- Express sidecar on port `4001:4000` exposing `/chat/{complete,stream}`, `/chat/byok/{complete,stream}`, `/chat/proxy/gemini`, `/chat/resume/:requestId` (10-min disconnect-safe SSE cache, `:95-167,903`), `/spark/generate/stream`, `/health`, `/debug/skills`.
- Connects internally to `MCP_INTERNAL_URL` (`http://risk-mcp-server:9001/zitadel/mcp`, `:81`).

## 4. Batch Ingestion (`worker.py`) & Catalog Connectors (`catalog_connector/`)
- **`worker.py`:** Batch CLI (not a polling daemon); validates JSON cards (`TavroAgentCard`), deduplicates via SHA-256 `source_hash` on `core.agents`, upserts 20+ `core.*` tables (`:1596-1637`), and fires non-retried async HTTP `POST` to `/api/v1/risk/classify-risk` via `ThreadPoolExecutor(max_workers=20)` (`:1435-1542`).
- **10 Catalog Connectors (`catalog_connector/connector/`):**
  - *Inbound via `worker.process_card()`:* Copilot/Dataverse (`copilot_connector.py`), AWS Bedrock (`bedrock_connector.py`), Databricks (`databricks_connector.py`), Snowflake Cortex (`snowflake_connector.py`), Google Gemini Discovery Engine (`gemini_connector.py`), Salesforce (`salesforce_connector.py`), ServiceNow 15-table sync (`servicenow_connector.py`), ServiceNow AICT Inbound (`aict_inbound_connector.py` — also writes `core.agents.parent_agent_internal_id` and `core.ai_models` directly).
  - *Inbound bypassing `worker.py`:* GitHub MCP (`mcp_connector/github_connector.py:303-483`) writes directly to `core.agent_mcp_servers`, `core.agent_tools`, `core.agent_prompt_templates`, `core.agent_resources`.
  - *Outbound:* ServiceNow AICT Outbound (`aict_outbound.py` / `aict_outbound_connector.py`), toggled live by `AICT_ENABLED` in `/app/.env`, creates records in `core_company`, `cmdb_ai_system_component_product_model`, and `alm_ai_system_digital_asset`.
  - **Known bug:** `catalog_connector/connector/__init__.py:9` imports missing `agent365_inbound_connector` (only present under `tavro_admin/catalog_connector/connector/`).

## 5. DataHub Integration (`datahub/`)
- **Vector RAG (`datahub-vector-ingest`):** One-shot ONNX `fastembed` (`all-MiniLM-L6-v2`, 384-dim) embeds `datahub/datahub.json` into `twin.datahub_context` (`datahub/ingest_datahub_vectors.py:54,137-185`), queried by `/api/v1/datahub-context/search` and Spark idea conversion.
- **DataHub GMS (`datahub-sample-loader`):** Emits Guidewire PolicyCenter templates to `DATAHUB_GMS_URL` (`http://datahub-gms:8080`) via `DatahubRestEmitter` (`datahub/ingest_industry_templates.py:1-303`).
