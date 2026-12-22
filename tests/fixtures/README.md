# SPEC Test Fixtures

This directory holds synthetic test repositories and expected-output assertions for validating `code-distiller` (SPEC v2.0).

## Fixtures
1. **`pov-sample-repo/`** (at workspace root) — Minimal React + ASP.NET Core + SQL fixture.
   - Expected assertions: `expected/pov-sample-repo.expected.json`
2. **`dotnet-react-sql-sample/`** — Synthetic medium-complexity .NET 8 + React + SQL Server solution containing:
   - Solution (`.sln`) with two projects: `Stratida.Onboarding.Api` (in-scope) and `Stratida.Legacy.WebForms` (excluded, `boundary` mode).
   - `.stratidaignore` excluding legacy code and `tools/` (`ignore` mode).
   - EF Core `DbContext`, `ModelSnapshot` (declared schema), and `AuditTimestampInterceptor` (EF `SaveChanges` writer of `LastUpdatedUtc`).
   - SQL stored procedure `dbo.usp_AdvanceApplicationStage` (direct writer of `LastUpdatedUtc` + dynamic SQL `sp_executesql` block).
   - `[Authorize(Policy = "OperationsManagerOnly")]` on `OnboardingController`.
   - MassTransit consumer `CreditDecisionConsumer` on topic `credit-decisions` and Hangfire job `StalledApplicationDigestJob`.
   - Placeholder secrets in `appsettings.json` to verify redaction.
   - Expected assertions: `expected/dotnet-react-sql-sample.expected.json` (maps directly to Q12-005 `AC-R1` through `AC-R5`).
