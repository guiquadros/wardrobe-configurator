# React and 3D components

| File | Responsibility |
|---|---|
| `ConfiguratorLoader.tsx` | Client boundary; loads `Configurator` without server rendering |
| `Configurator.tsx` | Composition root: editable configuration, view state, controls, save/load actions |
| `useSavedDesigns.ts` | Custom hook: saved list, busy/status state, create/update/delete, refresh on mount and window focus |
| `WardrobeScene.tsx` | R3F `Canvas`, lights, floor, contact shadows, `OrbitControls`, camera presets |
| `WardrobeModel.tsx` | Builds the wardrobe from the recipe; doors and drawers; door animation |
| `woodMaterial.ts` | Procedural wood: GLSL injected into `MeshStandardMaterial` |

## State

`Configurator` holds one `WardrobeInput` and replaces it immutably on every change, so the scene, price, dirty check, and API all read the same object. View-only state (`doorsOpen`, `frontView`, camera reset key) stays separate and is never saved. The *active* design (set by Load or Save) enables **Update**, which is disabled until the current configuration differs from the saved one. Finish buttons and swatches are generated from the recipe's finish list and colors.

## Scene

React Three Fiber (R3F) renders JSX such as `<mesh>` into real Three.js objects. `WardrobeModel` evaluates the recipe's fixed panels through `lib/recipe.ts`, then adds the dynamic parts (rail, drawers, doors). Door meshes are children of a `group` placed on the hinge edge, so rotating the group swings the door around the hinge; sliding doors translate on two depth planes. `useFrame` animates both with frame-rate-independent exponential damping (`THREE.MathUtils.damp`).

Materials are created with `useMemo` and passed as props. R3F only disposes objects it creates from JSX, so each material has a `useEffect` cleanup that calls `dispose()` when it is replaced or unmounted.

## Wood shader

`createWoodMaterial` keeps a `MeshStandardMaterial` (Three.js lighting and shadows) and uses `onBeforeCompile` to: pass the mesh UV to the fragment stage, add hash/value-noise helpers, and replace `diffuseColor` with `mix(darkWood, lightWood, grain)`, where `grain` combines noise-warped sine bands and fine pore noise. Recipe colors and grain scale are written into the GLSL source, so `customProgramCacheKey` gives each finish its own compiled program. The insertion points depend on Three.js shader chunk names (`<common>`, `<uv_vertex>`, `<color_fragment>`), which should be checked when upgrading Three.js. The same formula is implemented in `unity/Assets/Shaders/ProceduralWood.shader`.
