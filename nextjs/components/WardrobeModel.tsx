"use client";

import { useEffect, useMemo, useRef } from "react";
import { useFrame } from "@react-three/fiber";
import * as THREE from "three";
import {
  centimeters,
  deriveDrawerBlock,
  deriveLayout,
  evaluateBoxParts,
  type DrawerBlock,
  type MaterialSlot,
  type Vector3Tuple,
  type WardrobeLayout,
} from "@/lib/recipe";
import {
  getFinishSpecification,
  WARDROBE_SPEC,
  type WardrobeInput,
} from "@/lib/wardrobe";
import { createWoodMaterial } from "@/components/woodMaterial";

function box(
  position: Vector3Tuple,
  size: Vector3Tuple,
  material: THREE.Material,
  key?: string,
) {
  return (
    <mesh key={key} position={position} castShadow receiveShadow material={material}>
      <boxGeometry args={size} />
    </mesh>
  );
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
  position: Vector3Tuple;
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
  layout,
  block,
  material,
  frontMaterial,
  hardwareMaterial,
}: {
  config: WardrobeInput;
  layout: WardrobeLayout;
  block: DrawerBlock | null;
  material: THREE.Material;
  frontMaterial: THREE.Material;
  hardwareMaterial: THREE.Material;
}) {
  if (!block) return null;

  const { innerWidth, depth, thickness } = layout;
  const drawerSpec = WARDROBE_SPEC.geometry.drawer;
  const { drawerHeight, startY: drawerStartY } = block;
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
  const geometry = WARDROBE_SPEC.geometry;
  // Only the dimensions affect the layout; typing a design name should not rebuild the geometry.
  const layout = useMemo(
    () => deriveLayout({ width: config.width, height: config.height, depth: config.depth }),
    [config.width, config.height, config.depth],
  );
  const drawerBlock = useMemo(
    () => deriveDrawerBlock(layout, config.drawerCount, config.drawerPosition),
    [layout, config.drawerCount, config.drawerPosition],
  );
  const parts = useMemo(
    () => evaluateBoxParts(layout, config.interiorLayout, drawerBlock),
    [layout, config.interiorLayout, drawerBlock],
  );
  const { width, height, depth, thickness, innerWidth, bodyHeight, doorThickness, doorHeight } = layout;

  // Materials are created imperatively (not as JSX), so R3F does not dispose them for us.
  // Each effect frees the previous GPU resources when its material is replaced or unmounted.
  const bodyMaterial = useMemo(() => createWoodMaterial(getFinishSpecification(config.finish)), [config.finish]);
  const frontMaterial = useMemo(
    () => new THREE.MeshStandardMaterial({ ...WARDROBE_SPEC.materials.door, color: config.accentColor }),
    [config.accentColor],
  );
  const metalMaterial = useMemo(() => new THREE.MeshStandardMaterial(WARDROBE_SPEC.materials.metal), []);
  const hardwareMaterial = useMemo(() => new THREE.MeshStandardMaterial(WARDROBE_SPEC.materials.hardware), []);
  const mirrorMaterial = useMemo(() => new THREE.MeshStandardMaterial(WARDROBE_SPEC.materials.mirror), []);
  useEffect(() => () => bodyMaterial.dispose(), [bodyMaterial]);
  useEffect(() => () => frontMaterial.dispose(), [frontMaterial]);
  useEffect(() => () => metalMaterial.dispose(), [metalMaterial]);
  useEffect(() => () => hardwareMaterial.dispose(), [hardwareMaterial]);
  useEffect(() => () => mirrorMaterial.dispose(), [mirrorMaterial]);

  const materials: Record<MaterialSlot, THREE.Material> = {
    carcass: bodyMaterial,
    interior: bodyMaterial,
  };
  const leftMirror = config.mirror === "full" || config.mirror === "left";
  const rightMirror = config.mirror === "full" || config.mirror === "right";
  const railY = bodyHeight * (config.interiorLayout === "mixed" ? geometry.mixedRailRatio : geometry.hangingRailRatio);
  const doorProps = {
    doorHeight,
    doorThickness,
    doorsOpen,
    frontMaterial,
    mirrorMaterial,
    hardwareMaterial,
  };

  return (
    <group>
      {parts.map((part) => box(part.position, part.size, materials[part.material], part.id))}

      {config.interiorLayout !== "shelves" && (
        <mesh position={[0, railY, 0]} rotation={[0, 0, Math.PI / 2]} material={metalMaterial} castShadow>
          <cylinderGeometry args={[centimeters(geometry.railRadiusCm), centimeters(geometry.railRadiusCm), innerWidth * 0.88, 16]} />
        </mesh>
      )}

      <DrawerStack
        config={config}
        layout={layout}
        block={drawerBlock}
        material={bodyMaterial}
        frontMaterial={frontMaterial}
        hardwareMaterial={hardwareMaterial}
      />

      {config.doorStyle === "hinged" ? (
        <>
          <HingedDoor
            side="left"
            position={[-width / 2 + thickness, height / 2, depth / 2 + doorThickness / 2]}
            doorWidth={layout.hingedDoorWidth}
            mirror={leftMirror}
            {...doorProps}
          />
          <HingedDoor
            side="right"
            position={[width / 2 - thickness, height / 2, depth / 2 + doorThickness / 2]}
            doorWidth={layout.hingedDoorWidth}
            mirror={rightMirror}
            {...doorProps}
          />
        </>
      ) : (
        <>
          <SlidingDoor
            side="left"
            doorWidth={layout.slidingDoorWidth}
            panelThickness={thickness}
            depth={depth}
            mirror={leftMirror}
            {...doorProps}
          />
          <SlidingDoor
            side="right"
            doorWidth={layout.slidingDoorWidth}
            panelThickness={thickness}
            depth={depth}
            mirror={rightMirror}
            {...doorProps}
          />
        </>
      )}
    </group>
  );
}
