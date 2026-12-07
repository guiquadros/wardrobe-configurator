# Formify Wardrobe Configurator

A full-stack wardrobe configurator prototype built with Next.js, React, Three.js (React Three Fiber), GLSL, and a standalone Unity Built-in Render Pipeline demo.

## Project layout

- `nextjs/` — web application, API, and its technical design notes.
- `unity/` — Unity project and procedural material demonstration.
- `shared/` — engine-neutral wardrobe recipe consumed by both applications.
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

- Resize a mesh-built wardrobe and select oak or walnut finishes. The shared recipe and renderers also support a painted finish for configurations that contain it, although neither app currently offers it in the finish selector.
- Pick a front color, hinged/sliding doors, mirror placement, interior layout, drawer count, and drawer position.
- Orbit the preview, fully open/close doors to inspect the interior, and view an updating illustrative estimate.
- Save, load, list, and delete configurations through Next.js API Route Handlers.
- Inspect the matching procedural wood shader and interactive generated wardrobe in `unity/`.

The local JSON repository is designed for a single Node process and local use. It is not durable or concurrency-safe across multiple server instances and should be replaced with SQLite or a hosted database for deployment.

## Unity demo

Open `unity/` in Unity, open `Assets/Scenes/WardrobeWoodDemo.unity`, and press Play. The scene bootstrap loads the same recipe as the web app, builds a native Unity mesh assembly, and assigns the custom material at runtime. The in-game panel changes dimensions, finish, doors, interior, drawers, and mirrors; right-drag orbits, the scroll wheel zooms, and Space opens or closes the doors.

## AI usage

AI tools were used as development assistants throughout the assignment, not as a substitute for review or testing. I began by defining the main components and requirements, then used GitHub Copilot Free with Fusion to generate an initial prototype. I iterated on it with follow-up prompts and manual code changes until the web app was functional and the Unity project had a basic starting point.

I then used Codex with Terra 5.6 XHigh to improve the project substantially: fixing bugs, reorganizing the project structure, and developing the Unity demo into a usable application. After that, I continued iterating with GitHub Copilot Free and Fusion, adding features, fixing issues, and refining both the web and Unity experiences.

I reviewed the generated and modified files, tested the applications, and made manual changes whenever an output did not meet my expectations. I also reviewed the project design at the end. The `DESIGN.md` files throughout the project were written to document each building block for human contributors and to provide context for future AI-assisted iteration. AI suggestions were not assumed to be correct; I checked them and revised or rejected them as needed.

## Documentation map

- [`docs/Technical_Assignment.pdf`](./docs/Technical_Assignment.pdf) — assignment brief.
- [`nextjs/DESIGN.md`](./nextjs/DESIGN.md) — feature scope, architecture, data flow, and design decisions.
- [`nextjs/app/DESIGN.md`](./nextjs/app/DESIGN.md) — App Router and server/client rendering boundary.
- [`nextjs/components/DESIGN.md`](./nextjs/components/DESIGN.md) — React controls, Three.js scene, and GLSL material.
- [`nextjs/lib/DESIGN.md`](./nextjs/lib/DESIGN.md) — configuration model and file-backed persistence.
- [`nextjs/app/api/configurations/DESIGN.md`](./nextjs/app/api/configurations/DESIGN.md) — REST contract and validation.
- [`unity/DESIGN.md`](./unity/DESIGN.md) — Unity scene, procedural construction, and ShaderLab.
- [`shared/DESIGN.md`](./shared/DESIGN.md) — the cross-engine recipe and asset-sharing boundary.
