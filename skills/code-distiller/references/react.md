# SPEC Layer Guide: React & TypeScript Frontend

Load this guide when `package.json` includes `react` or when `.tsx`/`.jsx` files are present.

## What to Extract (always cite `file:line`)

### 1. Routes & Screens
- React Router (`<Route path="...">`, `createBrowserRouter`), Next.js file routes, or route comments (`// Route: /...`).
- Map each route to its top-level page/grid component and record the parent module.

### 2. Grids, Tables & Forms
- **Fluent UI `DetailsList`:** extract `columns: IColumn[]` (`key`, `name`, `fieldName`, `minWidth`, `maxWidth`, `isSorted`, `onColumnClick`, `onRender`), `selectionMode`, and container styles (`maxWidth`, `overflowX`).
- **AG Grid / MUI DataGrid / TanStack Table:** extract `columnDefs` / `columns`, `field` / `accessorKey`, sorting/filtering props, pagination props, and inline cell editors (`editable`, `cellEditor`, `onRender`).
- **Forms & Editors:** note whether the screen is read-only or supports create/edit/delete mutations.

### 3. Data Fetching & Contract Binding
- Inspect `fetch(...)`, `axios.*`, React Query (`useQuery`, `useMutation`), RTK Query, and generated clients (NSwag, OpenAPI Generator, Orval).
- Match each API call URL to its backend route to link frontend screens to backend modules.
- Compare the TypeScript interface/DTO properties against the columns/fields actually rendered on screen to identify **Available in Contract (Not Displayed)** fields.
- Tag generated client types as `[declared]` and hand-written TS interfaces as `[inferred]`.

### 4. UI & Layout Constraints
- Look for explicit comments (`// Constraint: ...`), fixed container widths, `overflowX: 'hidden'` (clipping vs. scrolling), column-count limits, and default sort indicators (`isSorted: true`).
- Flag mismatches between UI sort indicators and backend default sorting.

### 5. Frontend Permissions & Feature Flags
- Look for role/permission checks (`hasRole`, `canEdit`, `<RequireRole>`, policy hooks) and feature-flag checks (`useFeatureFlag`, `isEnabled`).
- If none exist on a screen, record "No UI role/permission gating found `[inferred]`" under Cross-Cutting.
