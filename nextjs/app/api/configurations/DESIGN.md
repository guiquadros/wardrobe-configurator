# Configuration API

## Contract

All payloads and responses are JSON.

| Method | Path | Purpose | Success |
|---|---|---|---|
| `GET` | `/api/configurations` | List saved configurations, newest first | `200 { configurations: [...] }` |
| `POST` | `/api/configurations` | Validate and save a new configuration | `201 { configuration: ... }` |
| `DELETE` | `/api/configurations?id=...` | Delete a saved configuration | `200 { deleted: true }` |

The client sends the editable configuration fields; the server assigns identity and timestamps. Validation is performed server-side even though the UI constrains input, because HTTP requests are untrusted. Invalid payloads return `400`; deleting an unknown ID returns `404`. Unexpected storage failures remain server errors and are not represented as a successful empty list.

## Why Route Handlers

In the App Router, `route.ts` exports functions named after HTTP methods. They provide a lightweight REST boundary without a separate Express server. The handler is deliberately thin: parse and validate, call the domain/storage function, serialize a response.
