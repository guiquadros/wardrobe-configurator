# Formify Wardrobe Configurator — Product & Technical Design

## Goal

Deliver a polished, self-contained prototype for configuring a made-to-measure wardrobe. The web application demonstrates a clear flow from React controls, through a typed configuration model, into a procedural Three.js scene and a Next.js API. The Unity project reads the same engine-neutral wardrobe recipe, recreates the procedural wood treatment, and builds the equivalent native mesh assembly at runtime.

## Experience

The configurator opens on a warm, editorial workshop-style screen: a live 3D wardrobe preview, a compact configuration panel, and a clear price estimate. The user can:

- Set width, height, and depth within safe, documented ranges.
- Choose a carcass finish and accent color.
- Select hinged or sliding doors, open either door style completely clear of the aperture to inspect the interior, and add a full-height mirror or a mirrored door.
- Choose an interior layout (hanging, shelves, or mixed) and change the number of drawers and their vertical position.
- Orbit and zoom the 3D preview, reset the camera, and view a front elevation.
- Name and save configurations, load a previous configuration, and delete saved entries.
- See a deterministic estimate update as dimensions and options change.

Controls stay usable at narrow viewport sizes; the preview remains the primary focus on desktop.

## Wardrobe construction

The wardrobe is assembled from box meshes rather than an imported model. Dimensions are in centimeters in the domain model and converted to Three.js world units (meters) at the rendering boundary. The carcass consists of two sides, top, bottom, and back. Interior shelves, hanging rail, drawers, drawer fronts, and doors are independently generated from the same configuration. The fixed panels are declared once in `../shared/wardrobe-spec.json` as symbolic box recipes; Three.js evaluates that blueprint into its native `BoxGeometry` objects.

The custom GLSL shader produces a procedural wood grain from UV coordinates and shader noise; no image texture or downloaded model is required. Other finishes use Three.js standard materials. Door colors use a shared matte standard material, and mirrors use a neutral, softly polished standard material. Mirrors are a lightweight visual proxy, not real-time reflections.

## Configuration model

`WardrobeConfig` is the canonical, versioned data shape shared by the UI, renderer, and API. It contains a stable ID, display name, dimensions, finish and color, door style and mirror selection, interior layout, drawer count/position, and update time. The server validates untrusted JSON at the API boundary and persists only valid records. Derived geometry and price are not persisted.

## Data flow

1. A user edits React state, which is initialized from a validated default configuration.
2. The 3D scene receives that configuration as props and rebuilds its primitive meshes/materials as needed.
3. Save sends a JSON representation to a Next.js Route Handler (`POST /api/configurations`).
4. The route validates the request and writes the record to a local JSON store using a serialized, atomic write.
5. Load/list and delete use `GET` and `DELETE /api/configurations`; the selected saved record becomes current UI state and the preview follows automatically.

The JSON store is appropriate for local development and a single Node process. It is not a multi-instance production database: serverless deployments and concurrent writers should use SQLite or a hosted database instead.

## Technical architecture

- **Next.js App Router:** page/layout, static assets, and server-side API route handlers.
- **React:** stateful controls, form validation feedback, save/load interactions, and accessible UI.
- **Three.js via React Three Fiber:** declarative scene graph, orbit controls, shadows, and procedural wardrobe meshes.
- **GLSL:** custom wood shader material compiled by Three.js.
- **Persistence:** validated JSON file under `data/`, created on first write and excluded from version control.
- **Shared recipe:** one versioned JSON source for dimension rules, finishes, material parameters, panel and shelf measurements, and door travel.
- **Unity:** standalone Built-in Render Pipeline project; a custom ShaderLab shader recreates the grain and a runtime bootstrap reads the recipe, constructs the sample wardrobe from primitive meshes, and exposes runtime configuration controls.

## Boundaries and deliberate prototype choices

- Dimensions are constrained to width 100–300 cm, height 180–260 cm, depth 45–80 cm.
- The price is an illustrative estimate, not a quote or checkout flow.
- Doors use damped visual motion. Sliding doors move to the cabinet sides for an unobstructed interior view, with the panels offset on separate depth planes to simulate tracks; physical tracks, collision, and manufacturing constraints are not simulated.
- The Unity sample is source-first: open the project in Unity and run its included scene. Unity editor/binary assets are not required to understand or inspect the shader and procedural build script.
- No authentication is included; saved configurations are shared in this local demo.

## Acceptance checklist

- [ ] `npm install` and `npm run dev` start the web app.
- [ ] Changing any supported option updates the mesh and estimate.
- [ ] Hinged doors animate; sliding doors move laterally.
- [ ] Save, list/load, and delete persist across app restarts.
- [ ] Invalid API input receives a clear 4xx response.
- [ ] `npm run lint` and `npm run build` succeed.
- [ ] Unity project contains an inspectable procedural shader and a scene that builds the sample wardrobe.
- [ ] README documents local setup.
