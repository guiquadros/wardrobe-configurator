import * as THREE from "three";
import type { FinishSpecification } from "@/lib/wardrobe";

// GLSL helpers inserted into the fragment shader. `woodHash` returns a stable pseudo-random
// value per 2D cell; `woodNoise` smoothly interpolates those values (value noise).
const WOOD_NOISE_GLSL = `
varying vec2 vWoodUv;

float woodHash(vec2 p) {
  return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float woodNoise(vec2 p) {
  vec2 i = floor(p);
  vec2 f = fract(p);
  f = f * f * (3.0 - 2.0 * f);
  return mix(
    mix(woodHash(i), woodHash(i + vec2(1.0, 0.0)), f.x),
    mix(woodHash(i + vec2(0.0, 1.0)), woodHash(i + vec2(1.0, 1.0)), f.x),
    f.y
  );
}`;

function glslColor(color: THREE.Color): string {
  return `vec3(${color.r.toFixed(5)}, ${color.g.toFixed(5)}, ${color.b.toFixed(5)})`;
}

/**
 * Creates a `MeshStandardMaterial` whose diffuse color is replaced by procedural wood grain.
 * Three.js still provides the physically based lighting and shadows; only the base color is custom.
 * The same formula is implemented in Unity's `ProceduralWood.shader`.
 */
export function createWoodMaterial(finish: FinishSpecification): THREE.MeshStandardMaterial {
  const lightWood = new THREE.Color(finish.lightWood);
  const darkWood = new THREE.Color(finish.darkWood);
  const grainScale = finish.grainScale;
  const material = new THREE.MeshStandardMaterial({
    color: "#ffffff",
    roughness: 0.62,
  });

  // `USE_UV` makes Three.js compile the UV attribute and the `vUv` varying into this material.
  material.defines = { ...material.defines, USE_UV: "" };
  material.onBeforeCompile = (shader) => {
    // Vertex stage: copy the mesh UV into our own varying so the fragment stage receives it interpolated.
    shader.vertexShader = shader.vertexShader
      .replace("#include <common>", "#include <common>\nvarying vec2 vWoodUv;")
      .replace("#include <uv_vertex>", "#include <uv_vertex>\nvWoodUv = vUv;");
    // Fragment stage: declare the helpers, then overwrite the material's base color after Three.js computed it.
    shader.fragmentShader = shader.fragmentShader
      .replace("#include <common>", `#include <common>\n${WOOD_NOISE_GLSL}`)
      .replace(
        "#include <color_fragment>",
        `#include <color_fragment>
        vec2 grainUv = vWoodUv * vec2(${grainScale.toFixed(2)}, ${(grainScale * 0.22).toFixed(2)});
        float warp = woodNoise(grainUv * 2.0) * 0.16;
        float bandSignal = sin((grainUv.x + warp + woodNoise(grainUv * 0.55) * 0.09) * 15.0);
        float pores = woodNoise(grainUv * 22.0) - 0.5;
        float grain = clamp(0.66 + bandSignal * 0.14 + pores * 0.08, 0.0, 1.0);
        diffuseColor.rgb = mix(${glslColor(darkWood)}, ${glslColor(lightWood)}, grain);`,
      );
  };
  // The colors are baked into the GLSL source, so each finish needs its own compiled program.
  material.customProgramCacheKey = () =>
    `formify-wood-${finish.lightWood}-${finish.darkWood}-${grainScale}`;

  return material;
}
