# App Router

- `layout.tsx` — HTML shell, metadata, global CSS. Server Component.
- `page.tsx` — the `/` page. Renders `ConfiguratorLoader`.
- `api/configurations/` — the REST endpoints (see its `DESIGN.md`).

## Server/client boundary

Files under `app/` are Server Components by default: they render on the server and ship no component JavaScript. The configurator needs browser-only features (state, events, `fetch` from the UI, WebGL), so `components/ConfiguratorLoader.tsx` is a Client Component (`"use client"`) that loads `Configurator` with `next/dynamic` and `ssr: false`. That keeps WebGL/`window` code out of server rendering while the page shell still renders normally, and it shows a loading screen while the 3D bundle downloads.
