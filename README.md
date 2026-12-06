# Formify Wardrobe Configurator

A full-stack wardrobe configurator prototype built with Next.js, React, Three.js (React Three Fiber), GLSL, and a standalone Unity Built-in Render Pipeline demo.

## Project layout

- `nextjs/` — web application, API, and its technical design notes.
- `unity/` — Unity project and procedural material demonstration.
- `docs/` — original technical assignment.

## Run the web app

Requirements: Node.js 20.9+ and npm.

```bash
cd nextjs
npm install
npm run dev
```

Open [http://localhost:3000](http://localhost:3000). Saved designs are persisted locally in `data/configurations.json` (created on first save and intentionally git-ignored).

```bash
npm run lint
npm run build
npm start
```

## Prototype features

- Resize a mesh-built wardrobe and select oak, walnut, or painted finishes.
- Pick a front color, hinged/sliding doors, mirror placement, interior layout, drawer count, and drawer position.
- Orbit the preview, open/close doors, and view an updating illustrative estimate.
- Save, load, list, and delete configurations through Next.js API Route Handlers.
- Inspect the matching procedural wood shader and generated wardrobe in `unity/`.

The local JSON repository is designed for a single Node process and local use. It is not durable or concurrency-safe across multiple server instances and should be replaced with SQLite or a hosted database for deployment.

## Unity demo

Open `unity/` in Unity, open `Assets/Scenes/WardrobeWoodDemo.unity`, and press Play. The scene bootstrap builds a cabinet from primitive meshes and assigns the custom material at runtime.

## Documentation map

- [`docs/Technical_Assignment.pdf`](./docs/Technical_Assignment.pdf) — assignment brief.
- [`nextjs/DESIGN.md`](./nextjs/DESIGN.md) — feature scope, architecture, data flow, and design decisions.
- [`nextjs/app/DESIGN.md`](./nextjs/app/DESIGN.md) — App Router and server/client rendering boundary.
- [`nextjs/components/DESIGN.md`](./nextjs/components/DESIGN.md) — React controls, Three.js scene, and GLSL material.
- [`nextjs/lib/DESIGN.md`](./nextjs/lib/DESIGN.md) — configuration model and file-backed persistence.
- [`nextjs/app/api/configurations/DESIGN.md`](./nextjs/app/api/configurations/DESIGN.md) — REST contract and validation.
- [`unity/DESIGN.md`](./unity/DESIGN.md) — Unity scene, procedural construction, and ShaderLab.
