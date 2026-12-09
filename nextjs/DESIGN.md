# Web configurator — design

## Goal

A self-contained prototype for configuring a made-to-measure wardrobe. It demonstrates a clear data flow: React controls → one typed configuration object → a procedural Three.js scene, and the same object ↔ a validated REST API ↔ persistent storage. The Unity project consumes the same recipe and API (see `../unity/DESIGN.md`).

## Architecture

```text
shared/wardrobe-spec.json ─┬─► lib/wardrobe.ts   types, defaults, validation (parseWardrobeInput), price
                           └─► lib/recipe.ts     centimeters → meters, box-part expressions

Browser                                              Node.js (Next.js server)
┌──────────────────────────────────────┐            ┌──────────────────────────────────────┐
│ Configurator (state: WardrobeInput)  │            │ app/api/configurations/route.ts      │
│  ├─ WardrobeScene → WardrobeModel    │            │ app/api/configurations/[id]/route.ts │
│  │   (R3F meshes, GLSL wood material)│   HTTP     │   validate with parseWardrobeInput   │
│  └─ useSavedDesigns ─► configurations├───────────►│            ▼                         │
│        Client (fetch)                │   JSON     │ lib/storage.ts → data/*.json         │
└──────────────────────────────────────┘            └──────────────────────────────────────┘
```

| Layer | Responsibility |
|---|---|
| `app/` | Routing, page shell, HTTP endpoints (`app/DESIGN.md`, `app/api/configurations/DESIGN.md`) |
| `components/` | React UI state, 3D scene, wood shader (`components/DESIGN.md`) |
| `lib/` | Framework-free domain logic, recipe math, API client, storage (`lib/DESIGN.md`) |
| `tests/` | Vitest unit tests (see below) |

## Data flow

1. `Configurator` owns the editable `WardrobeInput` (initialized from the recipe defaults). Every control replaces it immutably.
2. The 3D scene receives it as props; derived geometry is recomputed, never stored.
3. Saving sends the object to `POST /api/configurations`; the server validates it, strips unknown fields, assigns `id`/`updatedAt`, and persists it.
4. Loading copies a saved record back into the editable state; `PUT /api/configurations/{id}` updates it and `DELETE` removes it.
5. Transient view state (doors open, camera preset, status messages) never enters the saved object.

## Decisions

- **Meshes, not a model file.** The wardrobe is assembled from boxes so resizing moves and re-creates parts instead of stretching a fixed mesh.
- **Shared recipe.** Limits, options, finishes, and panel expressions live in one JSON file so web, API, and Unity cannot drift.
- **Validate at the boundary.** UI limits are a convenience; the API re-validates every request because HTTP input is untrusted.
- **Route Handlers + JSON file.** Satisfies the brief with no extra server or database. The store is single-process only; replace `lib/storage.ts` with SQLite/Postgres for deployment without changing the API contract.
- **Mirrors are a material proxy** (tinted, low roughness), not real-time reflections.
- **Price is illustrative**, not a quote.

## Tests

`npm test` runs Vitest in Node (no browser or server):

| File | Covers |
|---|---|
| `wardrobe.test.ts` | `parseWardrobeInput` (valid input, unknown-field stripping, every rejection rule), `toWardrobeInput`, `isSameInput`, price |
| `recipe.test.ts` | Expression evaluator, layout derivation, layout filtering, every panel inside the carcass at all dimension extremes |
| `storage.test.ts` | CRUD, newest-first order, 20 concurrent writes, atomic writes, legacy migration, invalid stores (temp folder via `FORMIFY_DATA_DIR`) |
| `configurationsRoutes.test.ts` | Each Route Handler called directly: 200/201/400/404/500 and response bodies |
| `configurationsClient.test.ts` | The browser client end to end: `fetch` is routed in-process to the real handlers and storage |

React components are not unit-tested; the UI is covered by manual and browser checks. Testing `useSavedDesigns` would add React Testing Library and jsdom.

## Prototype boundaries

- Dimensions: width 100–300 cm, height 180–260 cm, depth 45–80 cm; up to 4 drawers.
- No authentication: all saved designs are shared in this local demo.
- Door motion is visual only (no tracks, collisions, or manufacturing constraints).
