# Unity demo — design

A minimal Unity 6 (Built-in Render Pipeline) project. One scene, one bootstrap component, no imported models, textures, or third-party packages. It replicates the procedural wood material and the configurator using the shared recipe and the web API.

## Scripts

| Folder / file | Responsibility |
|---|---|
| `Components/WardrobeDemoBootstrap.cs` | Composition root: loads the recipe, creates camera/lights/floor, rebuilds on change, draws the IMGUI panel, runs API coroutines |
| `Components/WardrobeOrbitCamera.cs` | Right-drag orbit, scroll zoom, reset; offsets the view so the wardrobe is centered beside the panel |
| `Wardrobe/WardrobeBuilder.cs` | Builds the hierarchy (panels, rail, drawers, doors, handles, mirrors); owns and destroys its materials |
| `Wardrobe/WardrobeLayout.cs`, `RecipeExpression.cs`, `DrawerBlock.cs` | Same layout derivation, `+`/`-` expression evaluator, and drawer-block shelf omission as `nextjs/lib/recipe.ts` |
| `Wardrobe/SpecificationLoader.cs` | Loads `Resources/Formify/wardrobe-spec` and rejects incomplete recipes |
| `Wardrobe/MaterialFactory.cs` | Wood and Standard materials from recipe values (roughness → smoothness) |
| `Wardrobe/WardrobeConfiguration.cs` | Editable state; converts to/from API DTOs |
| `Wardrobe/DoorMotion.cs` | Exponential damping of a door's rotation or position (same constant as the web) |
| `Api/ConfigurationsApiClient.cs` | `UnityWebRequest` coroutines for list/get/create/update/delete; surfaces the API's `{ error }` message |
| `DTO/` | `JsonUtility` models for the recipe and the API (field names must match the JSON keys) |

Runtime scripts compile into the `WardrobeConfigurator` assembly (`Assets/Scripts/WardrobeConfigurator.asmdef`) so the test assemblies can reference them.

## Runtime flow

1. `Start` loads `Resources/Formify/wardrobe-spec` (symbolic link to `shared/wardrobe-spec.json`) and deserializes it with `JsonUtility`.
2. Any structural change calls `WardrobeBuilder.Build`, which destroys the previous hierarchy and materials, then creates cube/cylinder/sphere primitives whose local scale is the part size in meters. Rebuilding is cheap for ~30 primitives and keeps the code stateless.
3. Hinged doors are children of an empty pivot on the hinge edge; sliding doors move their own transform. `Update` ticks every `DoorMotion`.
4. The panel talks to `http://localhost:3000/api/configurations` (serialized on the component). Clicking a saved design fetches its latest version (`GET /{id}`); if it was deleted in the browser, or an update or delete fails, the list reloads and the error stays visible. The list also reloads when the Unity window regains focus, like the web app does on tab focus. A design saved in Unity appears in the browser and vice versa.

Unity is left-handed and Three.js right-handed. The port mirrors X (the camera looks from +Z, where screen-right is world -X), so the viewer's left door is built at +X.

IMGUI (`OnGUI`) keeps the demo self-contained (no Canvas, EventSystem, or UI assets). A production app would use UI Toolkit or uGUI.

## Procedural shader

`Assets/Shaders/ProceduralWood.shader` (`Formify/Procedural Wood`) is a ShaderLab file with one `ForwardBase` pass written in HLSL (`CGPROGRAM`):

- **Vertex:** object → clip space, world normal and position, UV pass-through.
- **Fragment:** the same grain formula as the web GLSL (scaled UV, value-noise warp, sine bands, pore noise, `lerp(dark, light, grain)`), multiplied by a simple Lambert term from the main directional light plus spherical-harmonics ambient.

It does not receive shadows or additional lights; the web version uses Three.js's physically based lighting, so colors match but pixels do not.

## Tests

Unity Test Framework, in two assemblies under `Assets/Tests/`:

| Assembly | Tests | Needs the server |
|---|---|---|
| `WardrobeConfigurator.Tests.EditMode` | `RecipeExpressionTests` (evaluator), `WardrobeSpecificationTests` (recipe sanity, layout math, every box part inside the carcass for all layouts and dimension extremes), `ApiContractTests` (DTO ↔ API JSON shapes) | No |
| `WardrobeConfigurator.Tests.PlayMode` | `ConfigurationsApiIntegrationTests`: create/list/update/delete through `ConfigurationsApiClient`, newest-first ordering, 404 for unknown IDs, 400 for values outside the recipe rules | Yes (`npm run dev`) |

Integration tests run in Play Mode because Edit Mode `[UnityTest]`s support only a limited set of yield instructions, while the client waits on `UnityWebRequest` operations. They check reachability once in `[OneTimeSetUp]` (a blocking `HttpClient` call, since that hook cannot be a coroutine); if the API is down they log a console warning and ignore the fixture. The URL comes from `ApiSettings` (`FORMIFY_API_URL`, then `Resources/Formify/api-settings.json`). Every test deletes the designs it creates.
