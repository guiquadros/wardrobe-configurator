"use client";

import { useMemo } from "react";
import * as THREE from "three";
import { ACCENT_COLORS, type WardrobeInput } from "@/lib/wardrobe";

type BoxSize = [number, number, number];

const WOOD_VERTEX_SHADER = `
  varying vec2 vUv;
  varying vec3 vPosition;
  void main() {
    vUv = uv;
    vPosition = position;
    gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
  }
`;

const WOOD_FRAGMENT_SHADER = `
  uniform vec3 uLightWood;
  uniform vec3 uDarkWood;
  uniform float uScale;
  varying vec2 vUv;
  varying vec3 vPosition;

  float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
  }

  float noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(
      mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
      mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x),
      f.y
    );
  }

  void main() {
    vec2 grainUv = vUv * vec2(uScale, uScale * 0.22);
    float warp = noise(grainUv * 2.0) * 0.16;
    float grain = sin((grainUv.x + warp + noise(grainUv * 0.55) * 0.09) * 52.0);
    grain = smoothstep(-0.15, 0.82, grain + noise(grainUv * 4.0) * 0.3);
    float pores = noise(grainUv * 22.0) * 0.08;
    vec3 wood = mix(uDarkWood, uLightWood, clamp(grain + pores, 0.0, 1.0));
    gl_FragColor = vec4(wood, 1.0);
    #include <tonemapping_fragment>
    #include <colorspace_fragment>
  }
`;

function box(
  position: [number, number, number],
  size: BoxSize,
  material: THREE.Material,
  options: { castShadow?: boolean; receiveShadow?: boolean } = {},
) {
  return (
    <mesh
      position={position}
      castShadow={options.castShadow ?? true}
      receiveShadow={options.receiveShadow ?? true}
      material={material}
    >
      <boxGeometry args={size} />
    </mesh>
  );
}

function makeWoodMaterial(finish: WardrobeInput["finish"]): THREE.ShaderMaterial {
  const walnut = finish === "walnut";
  return new THREE.ShaderMaterial({
    uniforms: {
      uLightWood: { value: new THREE.Color(walnut ? "#926342" : "#c89c69") },
      uDarkWood: { value: new THREE.Color(walnut ? "#38251d" : "#745238") },
      uScale: { value: walnut ? 9.5 : 8.0 },
    },
    vertexShader: WOOD_VERTEX_SHADER,
    fragmentShader: WOOD_FRAGMENT_SHADER,
  });
}

function DrawerStack({
  config,
  material,
  bodyHeight,
  innerWidth,
  depth,
  thickness,
}: {
  config: WardrobeInput;
  material: THREE.Material;
  bodyHeight: number;
  innerWidth: number;
  depth: number;
  thickness: number;
}) {
  if (config.drawerCount === 0) return null;
  const regionStart =
    config.drawerPosition === "bottom"
      ? bodyHeight * 0.1
      : config.drawerPosition === "middle"
        ? bodyHeight * 0.38
        : bodyHeight * 0.66;
  const drawerHeight = Math.min(0.145, bodyHeight * 0.085);
  const drawerDepth = Math.max(0.24, depth - thickness * 2 - 0.12);
  const frontMaterial = new THREE.MeshStandardMaterial({
    color: config.accentColor,
    roughness: 0.53,
    metalness: 0.02,
  });
  const handleMaterial = new THREE.MeshStandardMaterial({
    color: "#72685e",
    metalness: 0.62,
    roughness: 0.3,
  });
  const drawerWidth = innerWidth * 0.94;
  const frontZ = depth / 2 - thickness - 0.035;

  return (
    <group>
      {Array.from({ length: config.drawerCount }, (_, index) => {
        const y = Math.min(regionStart + drawerHeight * index, bodyHeight - drawerHeight * 1.2);
        return (
          <group key={index} position={[0, y, 0]}>
            {box([0, drawerHeight / 2, 0], [drawerWidth * 0.96, drawerHeight, drawerDepth], material)}
            {box([0, drawerHeight / 2, frontZ], [drawerWidth, drawerHeight * 0.94, 0.026], frontMaterial)}
            <mesh position={[0, drawerHeight / 2, frontZ + 0.018]} material={handleMaterial} castShadow>
              <sphereGeometry args={[0.018, 12, 8]} />
            </mesh>
          </group>
        );
      })}
    </group>
  );
}

function DoorMirror({ width, height, depth }: { width: number; height: number; depth: number }) {
  const mirrorMaterial = useMemo(
    () => new THREE.MeshStandardMaterial({ color: "#a9c2c0", metalness: 0.78, roughness: 0.16 }),
    [],
  );
  return box([0, 0, depth / 2 + 0.017], [width * 0.86, height * 0.82, 0.012], mirrorMaterial);
}

export function WardrobeModel({
  config,
  doorsOpen,
}: {
  config: WardrobeInput;
  doorsOpen: boolean;
}) {
  const width = config.width / 100;
  const height = config.height / 100;
  const depth = config.depth / 100;
  const thickness = 0.035;
  const innerWidth = width - thickness * 2;
  const bodyHeight = height - thickness;
  const shelfDepth = depth - thickness * 2 - 0.025;
  const doorThickness = 0.026;

  const woodMaterial = useMemo(() => makeWoodMaterial(config.finish), [config.finish]);
  const bodyMaterial = useMemo(
    () =>
      config.finish === "painted"
        ? new THREE.MeshStandardMaterial({ color: "#cfc8ba", roughness: 0.62 })
        : woodMaterial,
    [config.finish, woodMaterial],
  );
  const frontMaterial = useMemo(
    () =>
      new THREE.MeshStandardMaterial({
        color: config.accentColor || ACCENT_COLORS[0].value,
        roughness: 0.5,
      }),
    [config.accentColor],
  );
  const interiorMaterial = bodyMaterial;
  const doorWidth = innerWidth / 2;
  const doorCenterY = height / 2;
  const doorCenterZ = depth / 2 + doorThickness / 2;
  const leftMirror = config.mirror === "full" || config.mirror === "left";
  const rightMirror = config.mirror === "full" || config.mirror === "right";

  return (
    <group position={[0, 0, 0]}>
      {box([-width / 2 + thickness / 2, height / 2, 0], [thickness, height, depth], bodyMaterial)}
      {box([width / 2 - thickness / 2, height / 2, 0], [thickness, height, depth], bodyMaterial)}
      {box([0, height - thickness / 2, 0], [innerWidth, thickness, depth], bodyMaterial)}
      {box([0, thickness / 2, 0], [innerWidth, thickness, depth], bodyMaterial)}
      {box([0, height / 2, -depth / 2 + thickness / 2], [innerWidth, bodyHeight, thickness], bodyMaterial)}

      {config.interiorLayout !== "hanging" && (
        <>
          {box([0, bodyHeight * 0.38, 0], [innerWidth, 0.022, shelfDepth], interiorMaterial)}
          {box([0, bodyHeight * 0.68, 0], [innerWidth, 0.022, shelfDepth], interiorMaterial)}
          {config.interiorLayout === "shelves" &&
            box([0, bodyHeight * 0.52, 0], [innerWidth, 0.022, shelfDepth], interiorMaterial)}
        </>
      )}

      {config.interiorLayout !== "shelves" && (
        <mesh
          position={[0, bodyHeight * (config.interiorLayout === "mixed" ? 0.84 : 0.88), 0]}
          rotation={[0, 0, Math.PI / 2]}
          castShadow
        >
          <cylinderGeometry args={[0.012, 0.012, innerWidth * 0.88, 16]} />
          <meshStandardMaterial color="#9b8a73" metalness={0.36} roughness={0.42} />
        </mesh>
      )}

      <DrawerStack
        config={config}
        material={interiorMaterial}
        bodyHeight={bodyHeight}
        innerWidth={innerWidth}
        depth={depth}
        thickness={thickness}
      />

      {config.doorStyle === "hinged" ? (
        <>
          <group
            position={[-width / 2 + thickness, doorCenterY, doorCenterZ]}
            rotation={[0, doorsOpen ? -0.92 : 0, 0]}
          >
            {box([doorWidth / 2, 0, 0], [doorWidth, height - thickness * 2, doorThickness], frontMaterial)}
            {leftMirror && <DoorMirror width={doorWidth} height={height} depth={doorThickness} />}
            <mesh
              position={[doorWidth - 0.055, 0, doorThickness / 2 + 0.025]}
              castShadow
            >
              <sphereGeometry args={[0.018, 12, 8]} />
              <meshStandardMaterial color="#847766" metalness={0.65} roughness={0.28} />
            </mesh>
          </group>
          <group
            position={[width / 2 - thickness, doorCenterY, doorCenterZ]}
            rotation={[0, doorsOpen ? 0.92 : 0, 0]}
          >
            {box([-doorWidth / 2, 0, 0], [doorWidth, height - thickness * 2, doorThickness], frontMaterial)}
            {rightMirror && <DoorMirror width={doorWidth} height={height} depth={doorThickness} />}
            <mesh
              position={[-doorWidth + 0.055, 0, doorThickness / 2 + 0.025]}
              castShadow
            >
              <sphereGeometry args={[0.018, 12, 8]} />
              <meshStandardMaterial color="#847766" metalness={0.65} roughness={0.28} />
            </mesh>
          </group>
        </>
      ) : (
        <>
          <group position={[doorsOpen ? -doorWidth * 0.37 : -doorWidth * 0.43, doorCenterY, doorCenterZ]}>
            {box([0, 0, 0], [doorWidth * 1.08, height - thickness * 2, doorThickness], frontMaterial)}
            {leftMirror && <DoorMirror width={doorWidth * 1.08} height={height} depth={doorThickness} />}
            <mesh position={[doorWidth * 0.43, 0, doorThickness / 2 + 0.025]}>
              <boxGeometry args={[0.014, 0.09, 0.018]} />
              <meshStandardMaterial color="#847766" metalness={0.62} roughness={0.3} />
            </mesh>
          </group>
          <group position={[doorsOpen ? doorWidth * 0.37 : doorWidth * 0.43, doorCenterY, doorCenterZ + 0.035]}>
            {box([0, 0, 0], [doorWidth * 1.08, height - thickness * 2, doorThickness], frontMaterial)}
            {rightMirror && <DoorMirror width={doorWidth * 1.08} height={height} depth={doorThickness} />}
            <mesh position={[-doorWidth * 0.43, 0, doorThickness / 2 + 0.025]}>
              <boxGeometry args={[0.014, 0.09, 0.018]} />
              <meshStandardMaterial color="#847766" metalness={0.62} roughness={0.3} />
            </mesh>
          </group>
        </>
      )}
    </group>
  );
}
