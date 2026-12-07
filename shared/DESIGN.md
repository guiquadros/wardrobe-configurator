# Shared wardrobe recipe

`wardrobe-spec.json` is the canonical, engine-neutral source for the wardrobe's product values and fixed construction recipe. Both applications read it directly:

- The Next.js application imports it as JSON.
- Unity loads the same file as a `TextAsset` through an `Assets/Resources/Formify/wardrobe-spec.json` symbolic link.

The recipe owns values that should never quietly drift between implementations: dimension limits and defaults, finish/wood parameters, accent and utility-material values, fixed panel/shelf dimensions, door travel, and the box-part blueprint. A box part has a symbolic position and size expression such as `halfWidth - halfThickness`; both runtimes evaluate the same small expression language against the chosen dimensions.

The recipe and both renderers support Oak, Walnut, and Paint, but the current finish selectors in the web and Unity interfaces expose only Oak and Walnut. The API still accepts configurations with the painted finish.

The renderers still create native engine objects. A Three.js `BoxGeometry` cannot be handed directly to Unity's `MeshFilter`, and Unity materials and Three.js shaders are compiled for different graphics APIs. The shared recipe is therefore the durable unit of reuse for a *parametric* object: both engines produce the equivalent native mesh assembly from identical inputs rather than maintaining two sets of measurements or importing a static furniture file.

When changing the product, edit `wardrobe-spec.json` first. Changes to geometry expressions or material values take effect in both previews. Add renderer code only for an engine-specific capability, such as WebGL camera controls or Unity's runtime demo UI.

## Unity link

The resource link is intentionally a symbolic link, not a copied JSON file. It keeps Unity's `Resources` lookup while preserving one editable source. Git preserves symbolic links on macOS and Linux. On Windows, enable Developer Mode (or clone with symlink support) before opening the Unity project. If an environment cannot use symbolic links, replace the link locally with a copy for that environment, but do not commit the copy as a second source of truth.
