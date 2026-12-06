# Domain model and storage

## Domain model

`lib/wardrobe.ts` exposes the canonical configuration type, validation, and the illustrative price function. The options, defaults, range constraints, finish parameters, and fixed mesh recipe originate in `../../shared/wardrobe-spec.json`. Keeping this knowledge outside React and Three.js prevents the API, controls, renderers, and Unity project from quietly adopting different rules.

Dimensions are centimeters in saved data. Rendering converts to meters in one place. New saved records receive a UUID and timestamp on the server; clients do not get to choose a storage path or arbitrary ID.

## Persistence

`lib/storage.ts` implements the repository boundary over a JSON file in `data/`. The directory is created lazily and writes are serialized through a promise queue; each update is written to a temporary file and renamed over the store so readers do not observe a partially written document. Storage errors are allowed to reach the route handler rather than being disguised as empty success.

This is suitable for a local prototype and one Node process. For multiple processes, serverless hosting, or durable production data, replace the repository implementation with SQLite/Postgres and preserve the route/domain contracts.
