"use client";

import { useMemo, useRef } from "react";
import { useFrame } from "@react-three/fiber";
import * as THREE from "three";
import {
  getFinishSpecification,
  WARDROBE_SPEC,
  type WardrobeInput,
} from "@/lib/wardrobe";

type BoxSize = [number, number, number];
type Point = [number, number, number];

function box(
  position: Point,
  size: BoxSize,
  material: THREE.Material,
  key?: string,
) {
  return (
    <mesh key={key} position={position} castShadow receiveShadow material={material}>
      <boxGeometry args={size} />
    </mesh>
  );
}

function centimeters(value: number) {
  return value / 100;
}

/** Evaluates the recipe's intentionally tiny `a + b - c` expression language. */
function evaluateLinearExpression(expression: string, variables: Record<string, number>): number {
  const tokens = expression.replaceAll(" ", "").match(/[+-]?[^+-]+/g) ?? [];
  return tokens.reduce((total, token) => {
    const sign = token.startsWith("-") ? -1 : 1;
    const name = token.replace(/^[+-]/, "");
    const value = Number(name);
    const resolved = Number.isFinite(value) ? value : variables[name];
    if (resolved === undefined) {
      throw new Error(`Unknown wardrobe recipe value: ${name}`);
    }
    return total + sign * resolved;
  }, 0);
}

function makeWoodMaterial(finishId: WardrobeInput["finish"]): THREE.MeshStandardMaterial {
  const finish = getFinishSpecification(finishId);
  const lightWood = new THREE.Color(finish.lightWood ?? "#c89c69");
  const darkWood = new THREE.Color(finish.darkWood ?? "#745238");
  const grainScale = finish.grainScale ?? 8;
  const glslColor = (color: THREE.Color) =>
    `vec3(${color.r.toFixed(5)}, ${color.g.toFixed(5)}, ${color.b.toFixed(5)})`;
  const material = new THREE.MeshStandardMaterial({
    color: "#ffffff",
    roughness: 0.62,
  });

  material.defines = { ...material.defines, USE_UV: "" };
  material.onBeforeCompile = (shader) => {
    shader.vertexShader = shader.vertexShader
      .replace("#include <common>", "#include <common>\nvarying vec2 vWoodUv;")
      .replace("#include <uv_vertex>", "#include <uv_vertex>\nvWoodUv = vUv;");
    shader.fragmentShader = shader.fragmentShader
      .replace(
        "#include <common>",
        `#include <common>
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
        }`,
      )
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
  material.customProgramCacheKey = () =>
    `formify-wood-${finish.lightWood}-${finish.darkWood}-${grainScale}`;

  return material;
}

function DoorMirror({ width, height, depth, localX = 0, material }: { width: number; height: number; depth: number; localX?: number; material: THREE.Material }) {
  return box(
    [localX, 0, depth / 2 + 0.017],
    [width * WARDROBE_SPEC.geometry.doors.mirrorWidthRatio, height * 0.82, 0.012],
    material,
  );
}

function HingedDoor({
  side,
  position,
  doorWidth,
  doorHeight,
  doorThickness,
  doorsOpen,
  mirror,
  frontMaterial,
  mirrorMaterial,
  hardwareMaterial,
}: {
  side: "left" | "right";
  position: Point;
  doorWidth: number;
  doorHeight: number;
  doorThickness: number;
  doorsOpen: boolean;
  mirror: boolean;
  frontMaterial: THREE.Material;
  mirrorMaterial: THREE.Material;
  hardwareMaterial: THREE.Material;
}) {
  const group = useRef<THREE.Group>(null);
  const direction = side === "left" ? -1 : 1;
  const openAngle = THREE.MathUtils.degToRad(WARDROBE_SPEC.geometry.doors.hingedOpenDegrees) * direction;

  useFrame((_, delta) => {
    if (!group.current) return;
    group.current.rotation.y = THREE.MathUtils.damp(
      group.current.rotation.y,
      doorsOpen ? openAngle : 0,
      WARDROBE_SPEC.geometry.doors.openDamping,
      delta,
    );
  });

  const localX = side === "left" ? doorWidth / 2 : -doorWidth / 2;
  const handleX = side === "left" ? doorWidth - 0.055 : -doorWidth + 0.055;

  return (
    <group ref={group} position={position}>
      {box([localX, 0, 0], [doorWidth, doorHeight, doorThickness], frontMaterial)}
      {mirror && (
        <DoorMirror
          width={doorWidth}
          height={doorHeight}
          depth={doorThickness}
          localX={localX + direction * doorWidth * WARDROBE_SPEC.geometry.doors.mirrorOffsetRatio}
          material={mirrorMaterial}
        />
      )}
      <mesh position={[handleX, 0, doorThickness / 2 + 0.025]} material={hardwareMaterial} castShadow>
        <sphereGeometry args={[0.018, 12, 8]} />
      </mesh>
    </group>
  );
}

function SlidingDoor({
  side,
  doorWidth,
  doorHeight,
  doorThickness,
  panelThickness,
  depth,
  doorsOpen,
  mirror,
  frontMaterial,
  mirrorMaterial,
  hardwareMaterial,
}: {
  side: "left" | "right";
  doorWidth: number;
  doorHeight: number;
  doorThickness: number;
  panelThickness: number;
  depth: number;
  doorsOpen: boolean;
  mirror: boolean;
  frontMaterial: THREE.Material;
  mirrorMaterial: THREE.Material;
  hardwareMaterial: THREE.Material;
}) {
  const group = useRef<THREE.Group>(null);
  const direction = side === "left" ? -1 : 1;
  const closedX = direction * doorWidth * WARDROBE_SPEC.geometry.doors.slidingClosedRatio;
  const panelWidth = doorWidth * 1.08;
  const sideOverlap = 0.02;
  const openDistance = Math.min(
    doorWidth * WARDROBE_SPEC.geometry.doors.slidingOpenRatio,
    doorWidth + panelThickness + panelWidth / 2 - sideOverlap,
  );
  const openX = direction * openDistance;
  const zOffset = side === "left" ? doorThickness : 0;

  useFrame((_, delta) => {
    if (!group.current) return;
    group.current.position.x = THREE.MathUtils.damp(
      group.current.position.x,
      doorsOpen ? openX : closedX,
      WARDROBE_SPEC.geometry.doors.openDamping,
      delta,
    );
  });

  return (
    <group ref={group} position={[closedX, doorHeight / 2 + WARDROBE_SPEC.geometry.panelThicknessCm / 100, depth / 2 + doorThickness / 2 + zOffset]}>
      {box([0, 0, 0], [panelWidth, doorHeight, doorThickness], frontMaterial)}
      {mirror && (
        <DoorMirror
          width={panelWidth}
          height={doorHeight}
          depth={doorThickness}
          localX={direction * doorWidth * (0.08 + WARDROBE_SPEC.geometry.doors.mirrorOffsetRatio)}
          material={mirrorMaterial}
        />
      )}
      <mesh position={[direction * doorWidth * 0.505, 0, doorThickness / 2 + 0.025]} material={hardwareMaterial} castShadow>
        <boxGeometry args={[0.014, 0.09, 0.018]} />
      </mesh>
    </group>
  );
}

function DrawerStack({
  config,
  material,
  frontMaterial,
  hardwareMaterial,
  bodyHeight,
  innerWidth,
  depth,
  thickness,
}: {
  config: WardrobeInput;
  material: THREE.Material;
  frontMaterial: THREE.Material;
  hardwareMaterial: THREE.Material;
  bodyHeight: number;
  innerWidth: number;
  depth: number;
  thickness: number;
}) {
  if (config.drawerCount === 0) return null;

  const drawerSpec = WARDROBE_SPEC.geometry.drawer;
  const startRatio = config.drawerPosition === "middle"
    ? drawerSpec.middleRatio
    : drawerSpec.bottomRatio;
  const drawerHeight = Math.min(centimeters(drawerSpec.maxHeightCm), bodyHeight * drawerSpec.heightRatio);
  const drawerStartY = bodyHeight * startRatio;
  const drawerDepth = Math.max(centimeters(drawerSpec.minimumDepthCm), depth - thickness * 2 - 0.12);
  const drawerWidth = innerWidth * 0.94;
  const frontZ = depth / 2 - thickness - centimeters(drawerSpec.frontInsetCm);

  return (
    <group>
      {Array.from({ length: config.drawerCount }, (_, index) => {
        const y = drawerStartY + drawerHeight * index;
        return (
          <group key={index} position={[0, y, 0]}>
            {box([0, drawerHeight / 2, 0], [drawerWidth * 0.96, drawerHeight, drawerDepth], material)}
            {box([0, drawerHeight / 2, frontZ], [drawerWidth, drawerHeight * 0.94, centimeters(drawerSpec.frontThicknessCm)], frontMaterial)}
            <mesh position={[0, drawerHeight / 2, frontZ + 0.018]} material={hardwareMaterial} castShadow>
              <sphereGeometry args={[centimeters(drawerSpec.handleRadiusCm), 12, 8]} />
            </mesh>
          </group>
        );
      })}
    </group>
  );
}

export function WardrobeModel({
  config,
  doorsOpen,
}: {
  config: WardrobeInput;
  doorsOpen: boolean;
}) {
  const width = centimeters(config.width);
  const height = centimeters(config.height);
  const depth = centimeters(config.depth);
  const geometry = WARDROBE_SPEC.geometry;
  const thickness = centimeters(geometry.panelThicknessCm);
  const shelfThickness = centimeters(geometry.shelfThicknessCm);
  const doorThickness = centimeters(geometry.doorThicknessCm);
  const innerWidth = width - thickness * 2;
  const bodyHeight = height - thickness;
  const shelfDepth = depth - thickness * 2 - 0.025;
  const doorWidth = innerWidth / 2;
  const hingedDoorWidth = (innerWidth - centimeters(geometry.doors.hingedGapCm)) / 2;
  const doorHeight = height - thickness * 2;

  const variables = useMemo<Record<string, number>>(() => ({
    zero: 0,
    width,
    height,
    depth,
    thickness,
    halfWidth: width / 2,
    halfHeight: height / 2,
    halfDepth: depth / 2,
    halfThickness: thickness / 2,
    innerWidth,
    bodyHeight,
    shelfDepth,
    shelfThickness,
    shelfLowY: bodyHeight * geometry.shelfLowRatio,
    shelfHighY: bodyHeight * geometry.shelfHighRatio,
    shelfMiddleY: bodyHeight * geometry.shelfMiddleRatio,
  }), [bodyHeight, depth, geometry, height, innerWidth, shelfDepth, shelfThickness, thickness, width]);

  const woodMaterial = useMemo(() => makeWoodMaterial(config.finish), [config.finish]);
  const doorFinish = WARDROBE_SPEC.materials.door;
  const bodyMaterial = useMemo(() => {
    const finish = getFinishSpecification(config.finish);
    return finish.kind === "paint"
      ? new THREE.MeshStandardMaterial({ color: finish.baseColor ?? "#cfc8ba", roughness: finish.roughness ?? 0.62 })
      : woodMaterial;
  }, [config.finish, woodMaterial]);
  const frontMaterial = useMemo(
    () => new THREE.MeshStandardMaterial({ ...doorFinish, color: config.accentColor }),
    [config.accentColor, doorFinish],
  );
  const metalMaterial = useMemo(() => new THREE.MeshStandardMaterial(WARDROBE_SPEC.materials.metal), []);
  const hardwareMaterial = useMemo(() => new THREE.MeshStandardMaterial(WARDROBE_SPEC.materials.hardware), []);
  const mirrorMaterial = useMemo(
    () => new THREE.MeshStandardMaterial(WARDROBE_SPEC.materials.mirror),
    [],
  );
  const materials: Record<string, THREE.Material> = {
    carcass: bodyMaterial,
    interior: bodyMaterial,
  };
  const leftMirror = config.mirror === "full" || config.mirror === "left";
  const rightMirror = config.mirror === "full" || config.mirror === "right";
  const railY = bodyHeight * (config.interiorLayout === "mixed" ? geometry.mixedRailRatio : geometry.hangingRailRatio);

  return (
    <group>
      {WARDROBE_SPEC.boxParts
        .filter((part) => !part.layouts || part.layouts.includes(config.interiorLayout))
        .map((part) => box(
          part.position.map((expression) => evaluateLinearExpression(expression, variables)) as Point,
          part.size.map((expression) => evaluateLinearExpression(expression, variables)) as BoxSize,
          materials[part.material],
          part.id,
        ))}

      {config.interiorLayout !== "shelves" && (
        <mesh position={[0, railY, 0]} rotation={[0, 0, Math.PI / 2]} material={metalMaterial} castShadow>
          <cylinderGeometry args={[centimeters(geometry.railRadiusCm), centimeters(geometry.railRadiusCm), innerWidth * 0.88, 16]} />
        </mesh>
      )}

      <DrawerStack
        config={config}
        material={bodyMaterial}
        frontMaterial={frontMaterial}
        hardwareMaterial={hardwareMaterial}
        bodyHeight={bodyHeight}
        innerWidth={innerWidth}
        depth={depth}
        thickness={thickness}
      />

      {config.doorStyle === "hinged" ? (
        <>
          <HingedDoor
            side="left"
            position={[-width / 2 + thickness, height / 2, depth / 2 + doorThickness / 2]}
            doorWidth={hingedDoorWidth}
            doorHeight={doorHeight}
            doorThickness={doorThickness}
            doorsOpen={doorsOpen}
            mirror={leftMirror}
            frontMaterial={frontMaterial}
            mirrorMaterial={mirrorMaterial}
            hardwareMaterial={hardwareMaterial}
          />
          <HingedDoor
            side="right"
            position={[width / 2 - thickness, height / 2, depth / 2 + doorThickness / 2]}
            doorWidth={hingedDoorWidth}
            doorHeight={doorHeight}
            doorThickness={doorThickness}
            doorsOpen={doorsOpen}
            mirror={rightMirror}
            frontMaterial={frontMaterial}
            mirrorMaterial={mirrorMaterial}
            hardwareMaterial={hardwareMaterial}
          />
        </>
      ) : (
        <>
          <SlidingDoor
            side="left"
            doorWidth={doorWidth}
            doorHeight={doorHeight}
            doorThickness={doorThickness}
            panelThickness={thickness}
            depth={depth}
            doorsOpen={doorsOpen}
            mirror={leftMirror}
            frontMaterial={frontMaterial}
            mirrorMaterial={mirrorMaterial}
            hardwareMaterial={hardwareMaterial}
          />
          <SlidingDoor
            side="right"
            doorWidth={doorWidth}
            doorHeight={doorHeight}
            doorThickness={doorThickness}
            panelThickness={thickness}
            depth={depth}
            doorsOpen={doorsOpen}
            mirror={rightMirror}
            frontMaterial={frontMaterial}
            mirrorMaterial={mirrorMaterial}
            hardwareMaterial={hardwareMaterial}
          />
        </>
      )}
    </group>
  );
}
