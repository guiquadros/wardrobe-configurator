# React and 3D components

## State and UI

`Configurator` is the client-side composition root. It owns the current `WardrobeConfig`, transient door-open state, loading/saving feedback, and the list of saved configurations. Reusable controls emit typed updates; they do not talk to the API or rebuild geometry themselves. A single config state object keeps the UI and renderer synchronized.

The panel separates dimensions, material finish, door color, door, mirror, and interior controls. Door colors are selected directly from the swatches without a separate paint toggle. Native inputs are used where they provide good keyboard/accessibility behavior. Color swatches have text labels and selected state; save/load controls expose progress and errors. The Unity and web configurators use matching labels and drawer-position choices. Both finish selectors currently expose Oak and Walnut; the shared recipe and renderers also support Paint for configurations that already contain that finish.

## Three.js scene

React Three Fiber (R3F) is a React renderer for Three.js: JSX nodes such as `<mesh>` describe Three.js objects, and prop updates synchronize them with the scene. The wardrobe is composed from boxes whose positions and dimensions are derived from centimeters. Door groups pivot around their outer edges for hinge motion; sliding panels translate along the wardrobe width.

`WardrobeScene` owns camera, lighting, floor, and `OrbitControls`. `WardrobeModel` owns the configurable assembly. It evaluates the shared box-part blueprint and uses `useFrame` with exponential damping to animate groups toward their open or closed transforms. Hinged groups rotate around a true hinge pivot at 115°, while sliding panels move to the cabinet sides for an unobstructed interior view. Components remain separate so a scene concern (camera) cannot accidentally become part of the persisted configuration.

## Shader

The wood finish keeps its procedural distorted sinusoidal grain, injected into a `MeshStandardMaterial` so the grain receives scene lighting and the wardrobe panels cast and receive scene shadows. The shared finish recipe supplies its two wood colors and grain scale. The other finish choices also use `MeshStandardMaterial`.

The GLSL is intentionally small enough to inspect. It is not a physically accurate timber simulation; it demonstrates coordinate mapping, noise, and the GPU fragment pipeline while leaving surface lighting to Three.js. The shared recipe supplies the finish colors and grain scale, so the web shader and Unity shader start from the same material values even though their shader host languages differ.
