# Unity procedural material demo

## Project shape

This is a minimal Unity Built-in Render Pipeline project containing a scene, a small runtime bootstrap, and a custom ShaderLab shader. It intentionally has no imported furniture model, texture package, or third-party dependency.

## Runtime assembly

When the demo scene starts, `WardrobeDemoBootstrap` builds the wardrobe from Unity primitive cubes: side panels, top, base, back, shelves, and two doors. It creates a material using `Formify/Procedural Wood` and assigns it to the wood parts. This is analogous to the web model's many box meshes, expressed using Unity's `GameObject`, `MeshRenderer`, and `Transform` APIs.

## Procedural shader

`Assets/Shaders/ProceduralWood.shader` is a Built-in Render Pipeline vertex/fragment shader. It transforms mesh UVs, adds a small pseudo-noise distortion, and uses a periodic function to form grain bands between two color uniforms. The wood is calculated in the fragment shader rather than sampled from an image. The same visual idea is implemented in the web GLSL shader, with platform-appropriate shader APIs.

Open the project folder in Unity, open `Assets/Scenes/WardrobeWoodDemo.unity`, and press Play. The scene and source files can also be inspected without Unity installed.
