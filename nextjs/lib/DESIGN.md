# Domain logic, recipe, API client, and storage

Everything here is plain TypeScript with no React; `storage.ts` is server-only.

| File | Responsibility |
|---|---|
| `wardrobe.ts` | Types (`WardrobeInput`, `WardrobeConfig`), defaults, limits, `parseWardrobeInput`, `toWardrobeInput`, `isSameInput`, `estimatePrice` |
| `recipe.ts` | `deriveLayout` (centimeters → meters and named variables), `evaluateLinearExpression`, `deriveDrawerBlock`, `evaluateBoxParts` |
| `configurationsClient.ts` | Browser `fetch` wrapper for the API: URLs, verbs, JSON, and `{ error }` messages |
| `storage.ts` | JSON-file repository: list, get, create, update, delete |

## Validation

JSON imports are typed with widened `string` values, so allowed values (finishes, door styles, …) are enforced at runtime. `parseWardrobeInput(unknown)` checks every field against the shared recipe and returns a *new* clean object or `null` ("parse, don't validate"). The same function validates API requests and records read from disk.

## Recipe expressions

`boxParts` positions and sizes are strings such as `"-halfWidth + halfThickness"`. The evaluator only supports names and numbers joined by `+`/`-`, and throws on unknown names. Unity has an equivalent C# evaluator.

Drawers and shelves are positioned independently, so `evaluateBoxParts` omits any interior part (shelf) whose center falls inside the drawer block: the drawers occupy that compartment. The shelf the drawers rest on is kept, and carcass panels are never removed.

## Storage

- `data/configurations.json` is created lazily. `FORMIFY_DATA_DIR` overrides the folder (used by the tests).
- Writes are serialized through a promise queue (read-modify-write cannot interleave) and written to a temporary file that is renamed over the store, so readers never see a partial document.
- Records from earlier prototype versions are migrated on read (`drawerPosition: "top"` → `"middle"`, `finish: "painted"` → default finish). An invalid record makes reads fail loudly instead of silently dropping data.
- Suitable for one local Node process only. For multiple instances or serverless hosting, implement the same functions with SQLite/Postgres.
