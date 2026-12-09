# Formify Wardrobe Configurator

A full-stack prototype of a parametric wardrobe configurator: a Next.js web app with a live Three.js preview and a REST API for saved designs, plus a standalone Unity scene that rebuilds the same wardrobe with the same procedural wood material.

## Video Presentation
- Video: https://youtu.be/7xW9miBgSTQ
- Slides: https://docs.google.com/presentation/d/1xiUTX18otVInJC9GVQ6poeFPQAgESxn07wMsQKr5aZ4/

## Project layout

| Folder | Contents |
|---|---|
| `nextjs/` | Web app: React UI, Three.js scene (React Three Fiber + GLSL), Route Handlers, JSON-file storage |
| `unity/` | Unity 6 (Built-in Render Pipeline) scene, C# runtime builder, ShaderLab wood shader |
| `shared/` | `wardrobe-spec.json`: the engine-neutral product recipe read by both apps |
| `docs/` | Original assignment brief |

## Run the web app

Requirements: Node.js 22.12+ and npm.

```bash
cd nextjs
npm install
npm run dev      # http://localhost:3000
npm run lint     # ESLint (Next.js + TypeScript + React Hooks rules)
npm test         # Vitest unit tests (npm run test:coverage for a coverage report)
npm run build    # production build, includes the TypeScript check
```

Saved designs are written to `nextjs/data/configurations.json` (created on first save, git-ignored).

The web tests (`nextjs/tests/`) cover validation, recipe evaluation (every panel stays inside the carcass at all dimension extremes), file storage (including concurrent writes and legacy-data migration, in a temporary folder), every Route Handler status code, and the browser API client end to end against the real handlers. No server is needed.

## Run the Unity demo

Open `unity/` with Unity **6000.6.12f1**, open `Assets/Scenes/WardrobeWoodDemo.unity`, and press Play. The scene builds the wardrobe at runtime from the shared recipe. Right-drag orbits, the scroll wheel zooms, Space toggles the doors, and R resets the camera. With the web app running on port 3000, the panel can list, load, save, update, and delete the same designs as the browser.

### Unity tests

Open **Window → General → Test Runner**:

- **Edit Mode** (no server needed): recipe expression evaluator, layout derivation, recipe sanity checks (every panel fits inside the carcass at all dimension extremes), and the JSON contract between the C# DTOs and the API.
- **Play Mode**: integration tests for the configuration API through the Unity client (create, list, update, delete, 404s, and validation errors). Start the web app first (`npm run dev`). If the API is unreachable, a console warning is logged and the whole fixture is reported as ignored. Each test deletes the designs it creates.

### API URL configuration

- **Unity:** `unity/Assets/Resources/Formify/api-settings.json` (`configurationsApiUrl`). The `FORMIFY_API_URL` environment variable overrides it, which is handy for tests or CI.
- **Web:** `NEXT_PUBLIC_CONFIGURATIONS_API_URL` (see `nextjs/.env.example`; put overrides in `.env.local`). Empty means the app's own Route Handlers.

## Features

- Resize width, height, and depth within the recipe's limits; the carcass, shelves, rail, drawers, and doors are rebuilt from box meshes (no imported model).
- Three procedural wood finishes (Oak, Walnut, Ash) from one shader with different parameters, in GLSL on the web and ShaderLab/HLSL in Unity.
- Door color, hinged or sliding doors (animated fully open to inspect the interior), mirror placement, interior layout, drawer count and position.
- Orbit/front camera views and an illustrative price estimate.
- Save as new, load, update, and delete designs through a validated REST API; the saved list refreshes when the browser tab regains focus, so designs saved from Unity appear on the web.

## API

| Method | Path | Result |
|---|---|---|
| `GET` | `/api/configurations` | `200 { configurations }`, newest first |
| `POST` | `/api/configurations` | `201 { configuration }` |
| `GET` | `/api/configurations/{id}` | `200 { configuration }` or `404` |
| `PUT` | `/api/configurations/{id}` | `200 { configuration }` or `404` |
| `DELETE` | `/api/configurations/{id}` | `200 { deleted: true }` or `404` |

Invalid JSON or an invalid configuration returns `400 { error }`. Details: [`nextjs/app/api/configurations/DESIGN.md`](./nextjs/app/api/configurations/DESIGN.md).

The JSON-file store suits local, single-process use. For deployment it should be replaced by SQLite or a hosted database behind the same storage functions.

## Dependency versions

All runtime packages are on their latest stable release. Three development tools are intentionally held below their newest major because a required peer does not support it yet:

| Package | Version | Reason |
|---|---|---|
| `next`, `eslint-config-next` | 16.5.1 | Latest |
| `react`, `react-dom` | 19.3.1 | Latest (also the newest range supported by React Three Fiber: `>=19 <19.4`) |
| `three`, `@types/three` | 0.187.0 | Latest |
| `@react-three/fiber` / `@react-three/drei` | 9.8.2 / 10.7.9 | Latest |
| `typescript` | 6.0.3 | TypeScript 7 is available, but `typescript-eslint` (used by `eslint-config-next`) supports `<6.1.0` |
| `eslint` | 9.39.5 | ESLint 10 is available, but `eslint-plugin-react`, `eslint-plugin-jsx-a11y`, and `eslint-plugin-import` (bundled by `eslint-config-next`) support ESLint 9 at most |
| `vitest`, `@vitest/coverage-v8` | 5.1.2 | Latest |
| `@types/node` | 22.x | Matches the oldest supported runtime (`engines.node >=22.12`: the oldest maintained Node.js LTS, at the minor version Vitest requires), so the editor does not offer APIs that are missing on that version |

## Branding

The Formify name and logo belong to Formify and are used only to present this assignment. The mark in `nextjs/components/FormifyLogo.tsx` and `nextjs/app/icon.svg` uses the rectangle geometry of the icon published at formify.com.

## Unity: pipeline and input choices

The Unity demo uses the **Built-in Render Pipeline** and the **legacy Input Manager**. Unity Hub flags the Built-in pipeline as deprecated; that deprecation arrived in Unity 6.5. Most of this project was developed on Unity 6.3 LTS, where Built-in is fully supported, and moved to 6.6 only near the end, so a migration was not needed to deliver it.

Both were deliberate choices for a small, self-contained demo. The Built-in vertex/fragment shader mirrors the web GLSL almost line for line, which makes the "same material in two engines" comparison easy to read. The legacy `Input` API needs no extra package or input assets, and it is the API I can iterate with fastest, which let me spend the time on the shared recipe, the shader, and the API integration instead.

## Future improvements

Known limits of this prototype and the next steps, in priority order. Each one is localized to a specific layer.

- **Unity: migrate to URP.** Port `ProceduralWood.shader` to URP (`HLSLPROGRAM`, `UniversalForward`, main-light shadows), switch runtime materials to `Universal Render Pipeline/Lit`, and add URP pipeline assets. The grain formula, recipe, builder, and API client stay the same.
- **Unity: migrate to the Input System package.** Replace the `Input.GetKeyDown`, `GetMouseButton`, and axis calls in the bootstrap and orbit camera with Input Actions.
- **Unity: UI Toolkit** instead of the IMGUI panel.
- **Web: TSL shader** with uniforms (no per-finish shader programs) and WebGPU support.
- **Real-time design list.** Both apps currently reload the saved-design list on focus, on refresh, and after their own changes. Server-Sent Events (or WebSockets) from the API would push changes, so a design saved or deleted in one client appears in the other immediately.
- **Persistence:** SQLite or a hosted database with authentication and per-user designs.
- **Testing:** React component tests and Playwright visual checks for the 3D preview; CI running lint, type checks, web tests, and Unity tests.

## AI usage

AI tools were used as development assistants, never as a substitute for review or testing. The project went through three iterations:

1. **First prototype.** I first broke down the requirements and components, then gave GitHub Copilot Free (Fusion) a detailed prompt to produce a skeleton for the web app and Unity project. I iterated over its output until the web app was workable; the Unity version was still far from finished. Copilot Free performed poorly on that work, and I had to manually redo much of it. The web version also required substantial manual rework and an artifact-by-artifact review.
2. **Improvements and features.** I fixed bugs and reorganized the project structure. I introduced a shared cross-engine wardrobe recipe and reached a stable version of both applications. Codex (Terra 5.6, XHigh reasoning) accelerated the development, and I manually rewrote the remaining items and reviewed each artifact.
3. **Polishing and rework.** GitHub Copilot reviewed the full codebase. I addressed its findings and completed the rework: fixed breaking issues, finished the REST API, added update and delete flows to both apps, refactored large modules, completed the test coverage, upgraded dependencies, and rewrote the design notes.

In every iteration I reviewed the generated and modified code, tested both applications, and changed or rejected suggestions that did not meet my expectations. The `DESIGN.md` files document each building block for human contributors and as context for future AI-assisted work.

## Documentation map

- [`nextjs/DESIGN.md`](./nextjs/DESIGN.md) — scope, architecture, data flow, and decisions.
- [`nextjs/app/DESIGN.md`](./nextjs/app/DESIGN.md) — App Router and the server/client boundary.
- [`nextjs/app/api/configurations/DESIGN.md`](./nextjs/app/api/configurations/DESIGN.md) — REST contract and validation.
- [`nextjs/components/DESIGN.md`](./nextjs/components/DESIGN.md) — React state, Three.js scene, and GLSL material.
- [`nextjs/lib/DESIGN.md`](./nextjs/lib/DESIGN.md) — domain model, recipe evaluation, API client, and storage.
- [`shared/DESIGN.md`](./shared/DESIGN.md) — the cross-engine recipe.
- [`unity/DESIGN.md`](./unity/DESIGN.md) — Unity scene, runtime construction, API client, ShaderLab, and tests.
