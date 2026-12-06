# Next.js application

## Responsibility

The App Router owns page composition and the server API. `app/page.tsx` renders the client configurator; `app/layout.tsx` provides global metadata, fonts, and CSS. Interactive state stays on the client because sliders, controls, and the live 3D view need immediate feedback.

## Rendering boundary

The page imports the configurator with `next/dynamic` and disables server-side rendering for the WebGL canvas. This prevents browser-only WebGL/DOM APIs from being evaluated during server rendering while preserving a normal Next.js page shell.

## API routes

`app/api/configurations/route.ts` exposes `GET`, `POST`, and `DELETE`. Route handlers are the modern App Router equivalent of API Routes: each HTTP method is an exported function receiving a `Request` and returning a `Response`/`NextResponse`. They validate input before calling the storage layer and use status codes to distinguish bad input and missing records.

## Local development

Run `npm install`, then `npm run dev`; open `http://localhost:3000`. Data is created under `data/configurations.json` the first time a configuration is saved. The local JSON store is intentionally simple; see the root design for its deployment limitations.
