# Shared wardrobe recipe

`wardrobe-spec.json` is the engine-neutral source of truth for the product. The web app imports it as JSON; Unity loads it as a `TextAsset` through `unity/Assets/Resources/Formify/wardrobe-spec.json`, a symbolic link to this file.

| Section | Used for |
|---|---|
| `schemaVersion`, `unit` | Saved-record `version`; dimensions are centimeters |
| `dimensions`, `limits`, `options`, `defaults` | UI ranges and choices, API validation, initial state |
| `finishes` | Wood colors and grain scale for both shaders |
| `accentColors`, `materials` | Door colors and utility materials (door, metal, hardware, mirror, floor) |
| `geometry` | Panel thicknesses, shelf/rail ratios, drawer and door constants |
| `boxParts` | Fixed carcass panels and shelves as symbolic `position`/`size` expressions, optionally limited to `layouts` |

## Why a recipe instead of a shared asset

A mesh file (glTF/FBX) stores fixed vertices: it cannot add shelves or keep panel thickness when resized, and Three.js and Unity materials are not interchangeable. Sharing the *construction rules* lets each engine build equivalent native meshes from identical numbers. Engine-specific code is limited to rendering, cameras, UI, and animation APIs.

Interior parts (`material: "interior"`) are omitted by both renderers when their center falls inside the drawer stack, so drawers never cross a shelf.

The expression language is deliberately minimal (`+`/`-` of names and numbers). Anything that needs multiplication (for example, shelf heights as a ratio of the body height) is derived in code as a named variable, which keeps both evaluators trivial.

## Changing the product

Edit this file first; both previews pick up new values and new `boxParts` that use existing variables. Changing `schemaVersion` invalidates existing saved records unless a migration is added in `nextjs/lib/storage.ts`.

## Symbolic link

Git preserves the link on macOS and Linux. On Windows, enable Developer Mode or `core.symlinks` before cloning. Do not commit a copied file in its place.
