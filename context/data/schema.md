# Data Layer & Read/Write Matrix: Tavro (`TavroOrg/tavro`)

> Distilled by **SPEC v2.0** for **Clara**.
> **Source:** GitHub `github.com/TavroOrg/tavro` @ `main` (commit `ba030b2`)
> **Distilled on:** 2026-12-09
> **Engine:** PostgreSQL 16 (`Dockerfile.postgres.oss:1-3`) with `pgcrypto`, `vector` (`pgvector` 0.7.0), and `age` (Apache AGE `PG16/v1.5.0-rc0`, property graph `twin_graph`) `[declared]` (`sql/tavro_init_extensions.sql:8-17`, `sql/tavro_setup_all.sql:29-35,237-240`).

---

## 1. Schemas & Table Counts (68 Distinct Tables)
- **`core` (46 tables):** 14 primary entities (`agents`, `ai_models`, `ai_use_cases`, `business_applications`, `business_integrations`, `business_processes`, `columns`, `issues`, `playground_session`, `skills`, `spark_ideas`, `tables`, `tools`, `table_columns`), 18 agent child/attribute tables, and 14 junction tables. Most lack base `PRIMARY KEY` DDL and enforce uniqueness via `sql/core/zz_agent_upsert_unique_indexes.sql`.
- **`twin` (9 tables + 8 quarterly `context_log` partitions):** `company`, `dim_type` (9 seeded blueprint rows), `dim_node` (`VECTOR(1536)` HNSW + GIN FTS), `dim_edge`, `source_ref`, `dim_node_attachment`, `context_log` (range-partitioned `2025_q1`..`2026_q4`), `company_preferences`, `datahub_context` (`VECTOR(384)` HNSW). RLS enabled on `dim_node`, `dim_edge`, `source_ref`, `context_log` (`sql/tavro_setup_all.sql:266-269`).
- **`public` (7 tables):** `lookup` (`sql/public/lookup.sql:1`) + 6 attachment tables (`agent_attachment`, `ai_model_attachment`, `application_attachment`, `integration_attachment`, `process_attachment`, `use_case_attachment`).
- **`raw` (3 tables):** `agent_card_json`, `ingestion_log`, `run_time_logs` (no PKs or indexes declared).
- **`risk_management` (2 tables):** `agent_risk_assessment`, `agent_risk_scenarios` (unique indexes in `sql/risk_management/zz_agent_upsert_unique_indexes.sql:1-5`).
- **`curated` (1 table):** `agent_360` (`ux_curated_agent_360_agent_internal_id`).

---

## 2. Multi-Tenancy, Audit & Triggers
- **Multi-tenancy:** All 46 `core.*`, `curated.agent_360`, `risk_management.*`, and `public.lookup` tables carry `tenant_id TEXT` and `company_id TEXT`. `twin.*` uses `company_id UUID` (FK to `twin.company.id`). `raw.*` has `tenant_id` only. The 6 `public.*_attachment` tables have **neither** `tenant_id` nor `company_id`.
- **Audit columns:** `created_by`/`updated_by` exist **only** on `risk_management.*` (`sql/risk_management/agent_risk_assessment.sql:34-35`, `agent_risk_scenarios.sql:21-22`). `core.agents`, `core.agent_configurations`, and `core.agent_risk_assessments` use SCD Type-2 (`valid_from_ts`, `valid_to_ts`, `is_current`).
- **Triggers (6) & Views (3):**
  - `twin.set_updated_at()` (`sql/tavro_setup_all.sql:218-221`) attached `BEFORE UPDATE` on `twin.company`, `twin.dim_node`, `twin.company_preferences`, `twin.datahub_context`.
  - `core.populate_tenant_from_agent()` (`sql/core/zz_agent_upsert_unique_indexes.sql:422-445`) attached on `core.agent_tools` (backfills `tenant_id` from `core.agents`) and `core.tables` (no-op because function checks `TG_TABLE_NAME = 'agent_tools'`).
  - Views: `twin.active_nodes`, `twin.active_edges`, `twin.node_sources` (`sql/tavro_setup_all.sql:244-263`).

---

## 3. Core Read/Write Matrix (Key Tables & Multi-Writer Hotspots)
| Table / Key Columns | Readers (`file:line`) | Writers (`file:line`, kind) |
|---|---|---|
| `core.agents` (`source_hash`, `is_current`, `parent_agent_internal_id`, `updated_ts`) | `agents.py:218,1438`, `insights.py:572`, `worker.py:138,201`, `agent_library.py` | `agents.py:974,1630,1890` (`controller`); `upload_processor.py:150` (`service`); `worker.py:216-249` (`background-job`); `aict_inbound_connector.py:558-565` (`connector`); `mcp_server/server.py:350,893` via `AgentMetadataExporter` (`mcp`) |
| `core.agent_risk_assessments` | `agents.py:1438`, `risk.py:504`, `insights.py` | `services/db/db_functions.py:1664` (`temporal-activity`); `agents.py:1943` (`controller`, delete) |
| `curated.agent_360` (`snapshot_ts`) | `agents.py:218`, `agent_library.py`, `insights.py` | `services/db/db_functions.py:1983` (`temporal-activity`); `agents.py:1344,1708` (`controller`) |
| `risk_management.agent_risk_assessment` & `agent_risk_scenarios` | `risk.py:476,504` | `services/db/db_functions.py:193,248,401,561,639,721,782` (`temporal-activity` + `risk.py:525,551`) |
| `core.ai_models` | `ai_models.py:238,527` | `ai_models.py:511,827,876` (`controller`); `upload_processor.py:1278` (`service`); `worker.py:1281-1305` (`background-job`); `aict_inbound_connector.py:411-450,568-610` (`connector`) |
| `core.ai_use_cases` | `use_cases.py:359,638`, `mcp_server/server.py:718` | `use_cases.py:573,1012,1192` (`controller`); `upload_processor.py` (`service`); `worker.py:630-670,707-715` (`background-job`); `mcp_server/server.py:1029` (`mcp`) |
| `core.business_applications`, `core.business_processes`, `core.business_integrations` | `business_relations.py:3651,4294,4976`, `mcp_server/server.py:2566,2914` | `business_relations.py:1537,1689,1867,3779,4436,5125` (`controller`); `worker.py:778-876` (`background-job`) |
| `core.agent_mcp_servers`, `core.agent_tools`, `core.agent_prompt_templates`, `core.agent_resources` | `agents.py:1438`, `business_relations.py:6590` | `worker.py:399-444,1059-1081,1182-1203` (`background-job`); `github_connector.py:303-483` (`connector`, direct DB write); `trg_populate_tenant_agent_tools` (`trigger` on `agent_tools.tenant_id`) |
| `twin.dim_node`, `twin.dim_edge`, `twin.company` (`updated_at`) | `dim_nodes.py:52,129`, `dim_edges.py:33`, `graph.py:41,101,178`, `companies.py:74` | `companies.py:112,142`, `dim_nodes.py:150,218,390`, `blueprint.py:958-1047`, `business_relations.py` (`controller`); `twin.set_updated_at()` (`trigger` on `updated_at`) |
| `twin.datahub_context` (`embedding`) | `datahub_context.py:100,121,145`, `spark.py:1731` | `datahub/ingest_datahub_vectors.py:137-151` (`background-job`); `datahub_context_updated_at` (`trigger`) |
| `raw.run_time_logs` | *(no API reader found)* | `mcp_server/server.py:190-213` (`mcp` audit log on every tool call) |
| `public.lookup` | `lookup_values.py:65` | `tavro_api/api/lookup_defaults.py:295,330,357` (`service` on company create/delete); `tavro_admin` `/api/v1/admin/lookups` (`controller`) |
