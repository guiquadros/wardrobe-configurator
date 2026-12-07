# Configuration API

## Contract

All bodies are JSON. The client sends a `WardrobeInput` (the editable fields plus `version`); the server owns `id` and `updatedAt`.

| Method | Path | Success | Errors |
|---|---|---|---|
| `GET` | `/api/configurations` | `200 { configurations: WardrobeConfig[] }` newest first | `500` |
| `POST` | `/api/configurations` | `201 { configuration }` | `400`, `500` |
| `GET` | `/api/configurations/{id}` | `200 { configuration }` | `404`, `500` |
| `PUT` | `/api/configurations/{id}` | `200 { configuration }` (full replacement, new `updatedAt`) | `400`, `404`, `500` |
| `DELETE` | `/api/configurations/{id}` | `200 { deleted: true }` | `404`, `500` |

Errors use `{ error: string }`. `400` means malformed JSON or a value outside the shared recipe's rules; `500` responses carry a generic message while the cause is logged on the server.

## Implementation

- `route.ts` handles the collection; `[id]/route.ts` is a dynamic segment for one record (`params` is a `Promise` in Next.js 15+).
- `http.ts` is a colocated helper (not an endpoint): JSON parsing, validation, and error responses shared by both files.
- Handlers stay thin: parse → validate with `parseWardrobeInput` → call `lib/storage.ts` → map the result to a status code.
- `parseWardrobeInput` returns a new object with only known fields, so extra properties in a request are never persisted.
- `runtime = "nodejs"` is explicit because storage uses `node:fs`. `GET` handlers are dynamic by default since Next.js 15, so no caching configuration is needed.
