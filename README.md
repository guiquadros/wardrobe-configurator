# Formify Wardrobe Configurator

A full-stack wardrobe configurator prototype built with Next.js, React, Three.js (React Three Fiber), GLSL, and a standalone Unity Built-in Render Pipeline demo.

## Run the web app

Requirements: Node.js 20.9+ and npm.

```bash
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

The local JSON repository is designed for a single Node process and local demonstration. It is not durable or concurrency-safe across multiple server instances and should be replaced with SQLite or a hosted database for deployment.

## Unity demo

Open `unity/` in Unity 2022.3 LTS or later, open `Assets/Scenes/WardrobeWoodDemo.unity`, and press Play. The scene bootstrap builds a cabinet from primitive meshes and assigns the custom material at runtime. Unity-generated directories are ignored by git.

## Documentation map

- [`DESIGN.md`](./DESIGN.md) — feature scope, architecture, data flow, and design decisions.
- [`app/DESIGN.md`](./app/DESIGN.md) — App Router and server/client rendering boundary.
- [`components/DESIGN.md`](./components/DESIGN.md) — React controls, Three.js scene, and GLSL material.
- [`lib/DESIGN.md`](./lib/DESIGN.md) — configuration model and file-backed persistence.
- [`app/api/configurations/DESIGN.md`](./app/api/configurations/DESIGN.md) — REST contract and validation.
- [`unity/DESIGN.md`](./unity/DESIGN.md) — Unity scene, procedural construction, and ShaderLab.
