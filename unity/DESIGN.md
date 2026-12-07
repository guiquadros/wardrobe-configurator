# Unity procedural material demo

## Project shape

This is a minimal Unity Built-in Render Pipeline project containing a scene, a runtime configurator, an orbit camera, and a custom ShaderLab shader. It intentionally has no imported furniture model, texture package, or third-party dependency.

## Runtime assembly

When the demo scene starts, `WardrobeDemoBootstrap` loads `Resources/Formify/wardrobe-spec.json`, which is a symbolic link to `../../shared/wardrobe-spec.json`. It evaluates the same box-part expressions used by the web model and builds Unity primitive cubes for side panels, top, base, back, shelves, drawers, and doors. It then assigns the selected shared finish parameters to `Formify/Procedural Wood`.

The Unity preview also requests `GET http://localhost:3000/api/configurations` on startup and offers a refresh button. Each returned saved design uses the same versioned configuration fields as the web UI; selecting one applies its dimensions, finish, doors, interior, and drawers to the runtime model. The web and Unity finish selectors currently expose Oak and Walnut; the shared recipe and renderers also support Paint for configurations that already contain that finish.

The saved-design controls are grouped under **Your design**, with separate **Load** and **Save** boxes. Load contains the refresh button, API status, and selectable saved-design rows showing each design's name, dimensions, and drawer count. Save contains the design-name field and **Save Current Design** button. Saving sends the same `WardrobeInput` JSON shape with `POST /api/configurations`, so a design saved in Unity appears in the web saved-design list and vice versa. Start the Next.js app on port 3000 to use this bridge. The API URL is serialized on the scene's bootstrap component so it can be changed for another host. Changing drawer count opens the doors when they are closed and keeps them open when they are already open.

The runtime panel exposes dimensions, finishes, hinged/sliding doors, interior layout, drawers, mirrors, and complete door opening. Door colors are selected directly from the swatches without a separate paint toggle. Door colors use a shared matte standard material, and mirrors use a neutral, softly polished standard material. Sliding mirrors stay visible on their selected side, handles sit outside the mirror area, and open panels overlap the cabinet edge slightly to avoid a visible gap. Hinged door panels are children of a hinge `Transform`, so their animated local rotation happens around the correct outer edge. The camera component provides right-mouse orbit and scroll-wheel zoom. This makes the Unity sample a small working configurator rather than a static material display.

## Procedural shader

`Assets/Shaders/ProceduralWood.shader` is a Built-in Render Pipeline vertex/fragment shader. It transforms mesh UVs, adds a small pseudo-noise distortion, and uses a periodic function to form grain bands between two color uniforms. It also passes a world-space normal to the fragment stage and applies ambient plus directional lighting, so the material responds to the demo light. The wood is calculated in the fragment shader rather than sampled from an image. The same visual idea is implemented in the web GLSL shader, with platform-appropriate shader APIs.

Open the project folder in Unity, open `Assets/Scenes/WardrobeWoodDemo.unity`, and press Play. The scene and source files can also be inspected without Unity installed.
