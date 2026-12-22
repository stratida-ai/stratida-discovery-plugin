# SPEC Layer Guide: ASP.NET Core Backend

Load this guide when `*.csproj` references `Microsoft.NET.Sdk.Web` or `Microsoft.AspNetCore.*`, or when C# controllers/minimal APIs are present.

## What to Extract (always cite `file:line`)

### 1. Endpoints & Routing
- **Controllers:** `[ApiController]`, `[Route("...")]`, `[HttpGet]`, `[HttpPost]`, `[HttpPut]`, `[HttpPatch]`, `[HttpDelete]`, `[FromQuery]`, `[FromRoute]`, `[FromBody]`.
- **Minimal APIs:** `app.MapGet`, `MapPost`, `MapPut`, `MapPatch`, `MapDelete`, `MapGroup`.
- **Declared OpenAPI:** If a committed `swagger.json` or `openapi.json`/`.yaml` exists, treat it as `[declared]` and compare against controller routes/DTOs; flag any mismatch.

### 2. Contracts & DTOs
- Extract every request/response DTO class or `record`, its properties, C# types, and nullability (`string?` vs. `string`).
- Record whether endpoints return unpaged lists (`ToList()`, `ToListAsync()`) or paged envelopes (`Skip`/`Take`, `PageSize`, `TotalCount`).
- Check whether query parameters (such as `sortBy`, `filter`, `stage`) are actually applied in the query or **accepted and ignored**.

### 3. Business Logic, Mapping & Derived Fields
- **Projections & Computed Properties:** `.Select(x => new Dto { ... })`, expression-bodied properties, and service methods. Flag every hardcoded threshold (`AddDays(-5)`), case-sensitive string literal (`CurrentStage == "Underwriting"`), and status transition.
- **AutoMapper / Mapster:** inspect `Profile` classes (`CreateMap<Entity, Dto>()`, `.ForMember(...)`) — derived logic frequently lives here.
- **MediatR / FluentValidation:** inspect `IRequestHandler<,>` and `AbstractValidator<T>` for rules and validation constraints.
- **Code-vs-Comment Disagreements:** always compare inline comments against the actual expression (e.g., a comment claiming "time in stage" when the code checks `LastUpdatedUtc`). Record the disagreement explicitly.

### 4. Authorization & Cross-Cutting
- Extract `[Authorize]`, `[Authorize(Roles = "...")]`, `[Authorize(Policy = "...")]`, `[AllowAnonymous]`, and `AddAuthorization` policy registrations.
- Record at class level and action level under **Cross-Cutting**.

### 5. Data Access (for the Read/Write Matrix)
- For every controller/service/handler that queries or mutates a `DbContext`, repository, or Dapper/ADO.NET command, record which tables and columns it **reads** and **writes**.
