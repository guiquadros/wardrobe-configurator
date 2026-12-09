import { WARDROBE_SPEC, type DrawerPosition, type InteriorLayout, type WardrobeInput } from "@/lib/wardrobe";

export type Vector3Tuple = [number, number, number];

export type MaterialSlot = (typeof WARDROBE_SPEC.boxParts)[number]["material"];

export type EvaluatedBoxPart = {
  id: string;
  label: string;
  material: MaterialSlot;
  position: Vector3Tuple;
  size: Vector3Tuple;
};

/** Measurements in meters (Three.js world units) derived from a configuration in centimeters. */
export type WardrobeLayout = {
  width: number;
  height: number;
  depth: number;
  thickness: number;
  shelfThickness: number;
  doorThickness: number;
  innerWidth: number;
  bodyHeight: number;
  shelfDepth: number;
  slidingDoorWidth: number;
  hingedDoorWidth: number;
  doorHeight: number;
  /** Named values that the `boxParts` expressions may reference. */
  variables: Record<string, number>;
};

/** Vertical extent of the drawer stack, in meters from the floor. */
export type DrawerBlock = {
  startY: number;
  endY: number;
  drawerHeight: number;
};

export function centimeters(value: number): number {
  return value / 100;
}

export function deriveLayout(config: Pick<WardrobeInput, "width" | "height" | "depth">): WardrobeLayout {
  const geometry = WARDROBE_SPEC.geometry;
  const width = centimeters(config.width);
  const height = centimeters(config.height);
  const depth = centimeters(config.depth);
  const thickness = centimeters(geometry.panelThicknessCm);
  const shelfThickness = centimeters(geometry.shelfThicknessCm);
  const innerWidth = width - thickness * 2;
  const bodyHeight = height - thickness;
  const shelfDepth = depth - thickness * 2 - 0.025;

  return {
    width,
    height,
    depth,
    thickness,
    shelfThickness,
    doorThickness: centimeters(geometry.doorThicknessCm),
    innerWidth,
    bodyHeight,
    shelfDepth,
    slidingDoorWidth: innerWidth / 2,
    hingedDoorWidth: (innerWidth - centimeters(geometry.doors.hingedGapCm)) / 2,
    doorHeight: height - thickness * 2,
    variables: {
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
    },
  };
}

/**
 * Evaluates the recipe's intentionally tiny `a + b - c` expression language:
 * terms are variable names or numeric literals joined by `+` or `-`.
 * Unknown names throw instead of silently producing `NaN` geometry.
 */
export function evaluateLinearExpression(expression: string, variables: Record<string, number>): number {
  const tokens = expression.replaceAll(" ", "").match(/[+-]?[^+-]+/g) ?? [];
  return tokens.reduce((total, token) => {
    const sign = token.startsWith("-") ? -1 : 1;
    const name = token.replace(/^[+-]/, "");
    const literal = Number(name);
    const resolved = Number.isFinite(literal)
      ? literal
      : Object.hasOwn(variables, name) ? variables[name] : undefined;
    if (resolved === undefined) {
      throw new Error(`Unknown wardrobe recipe value: ${name}`);
    }
    return total + sign * resolved;
  }, 0);
}

/** Returns where the drawer stack sits, or `null` when there are no drawers. */
export function deriveDrawerBlock(
  layout: WardrobeLayout,
  drawerCount: number,
  drawerPosition: DrawerPosition,
): DrawerBlock | null {
  if (drawerCount === 0) return null;
  const drawer = WARDROBE_SPEC.geometry.drawer;
  const startRatio = drawerPosition === "middle" ? drawer.middleRatio : drawer.bottomRatio;
  const drawerHeight = Math.min(centimeters(drawer.maxHeightCm), layout.bodyHeight * drawer.heightRatio);
  const startY = layout.bodyHeight * startRatio;
  return { startY, endY: startY + drawerHeight * drawerCount, drawerHeight };
}

/**
 * Returns the fixed panels and shelves of the shared recipe that apply to the selected interior layout.
 * Interior parts (shelves) whose center falls inside the drawer block are omitted, because the drawers
 * occupy that compartment. A shelf the drawers rest on (center exactly at the block's base) is kept.
 */
export function evaluateBoxParts(
  layout: WardrobeLayout,
  interiorLayout: InteriorLayout,
  drawerBlock: DrawerBlock | null = null,
): EvaluatedBoxPart[] {
  return WARDROBE_SPEC.boxParts
    .filter((part) => !part.layouts || part.layouts.includes(interiorLayout))
    .map((part) => ({
      id: part.id,
      label: part.label,
      material: part.material,
      position: part.position.map((expression) => evaluateLinearExpression(expression, layout.variables)) as Vector3Tuple,
      size: part.size.map((expression) => evaluateLinearExpression(expression, layout.variables)) as Vector3Tuple,
    }))
    .filter((part) => !(drawerBlock && part.material === "interior" && isInsideDrawerBlock(part.position[1], drawerBlock)));
}

function isInsideDrawerBlock(centerY: number, block: DrawerBlock): boolean {
  return centerY > block.startY && centerY < block.endY;
}
