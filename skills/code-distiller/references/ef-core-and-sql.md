# SPEC Layer Guide: EF Core & SQL Server

Load this guide when `*.csproj` references `Microsoft.EntityFrameworkCore.*` or `Dapper`/`Microsoft.Data.SqlClient`, or when `*.sql` / `*.sqlproj` files are present.

## What to Extract (always cite `file:line`)

### 1. Declared Schema (Preferred Sources of Truth)
Check these in priority order and tag facts as `[declared]`:
1. **`*ModelSnapshot.cs`** (EF Core current schema snapshot) and EF **Migrations** (`Up(MigrationBuilder ...)`).
2. **`.sqlproj` / `CREATE TABLE` / `CREATE INDEX` scripts** (DDL files, DbUp/Flyway scripts).
3. **`DbContext.OnModelCreating` / `IEntityTypeConfiguration<T>`** (`ToTable`, `HasKey`, `HasIndex`, `Property(...).HasMaxLength(...)`).

If a `DbContext` entity or raw SQL query disagrees with `ModelSnapshot.cs` or `CREATE TABLE`, record the declared definition and **flag the disagreement**.

### 2. Tables, Columns & Indexes
- Table name (including schema, e.g., `dbo.OnboardingApplications`), primary keys, column names, SQL data types, nullability, default values, and foreign keys.
- All indexes (clustered PKs, non-clustered `CREATE INDEX`, `HasIndex`) — critical for checking `serverSideSortIndexedOnly`.

### 3. Stored Procedures, Views & Triggers
In .NET + SQL Server codebases, significant business logic and writes live in SQL objects:
- **Stored Procedures (`CREATE [OR ALTER] PROCEDURE`):** parameters, `SELECT` (reads), `INSERT`/`UPDATE`/`DELETE`/`MERGE` (writes per column), and hardcoded business rules.
- **Triggers (`CREATE [OR ALTER] TRIGGER`):** which table/event triggers them and which columns they mutate (especially audit timestamps like `LastUpdatedUtc`).
- **Views (`CREATE [OR ALTER] VIEW`):** underlying tables and computed columns.
- **Dynamic SQL Risk:** whenever you see `EXEC sp_executesql`, `EXEC(@sql)`, or string-concatenated SQL (`ExecuteSqlRaw`), **flag the exact `file:line` in the `Unverified` section** as a *possible unlisted writer/reader*.

### 4. EF Core Interceptors & SaveChanges Overrides
- Scan for classes inheriting `SaveChangesInterceptor`, `ISaveChangesInterceptor`, or overriding `DbContext.SaveChanges` / `SaveChangesAsync`.
- Record every property mutated automatically on `EntityState.Added` or `EntityState.Modified` (e.g., `LastUpdatedUtc = DateTime.UtcNow`) as an **`ef-interceptor` writer** in the Read/Write Matrix.

### 5. Column-Level Read/Write Matrix (`context/data/schema.md`)
For every **in-scope table**, build a column-level matrix:
- Columns: `Table.Column | Readers (file:line) | Writers (file:line, kind)`
- Writer kinds: `controller`, `service`, `ef-interceptor`, `stored-procedure`, `trigger`, `message-consumer`, `background-job`, `excluded-boundary`.
- For **excluded areas in `boundary` mode**, record **table-level** touchpoints only (table name + excluded project/path + exclusion reason; never document internal legacy classes or methods).
