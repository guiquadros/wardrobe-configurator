import { describe, expect, it } from "vitest";
import {
  centimeters,
  deriveDrawerBlock,
  deriveLayout,
  evaluateBoxParts,
  evaluateLinearExpression,
} from "@/lib/recipe";
import { DIMENSION_LIMITS, DRAWER_POSITIONS, INTERIOR_LAYOUTS, LIMITS, WARDROBE_SPEC } from "@/lib/wardrobe";

const variables = { zero: 0, height: 2.2, halfWidth: 0.9, halfThickness: 0.0175 };

describe("evaluateLinearExpression", () => {
  it.each([
    ["zero", 0],
    ["height", 2.2],
    ["-halfWidth + halfThickness", -0.8825],
    ["halfWidth-halfThickness", 0.8825],
    ["height - 0.5", 1.7],
    ["+1.25", 1.25],
  ])("evaluates %j", (expression, expected) => {
    expect(evaluateLinearExpression(expression, variables)).toBeCloseTo(expected, 6);
  });

  it("throws for unknown names instead of returning NaN", () => {
    expect(() => evaluateLinearExpression("halfWidth + typo", variables)).toThrow("Unknown wardrobe recipe value: typo");
  });

  it("does not resolve inherited object properties", () => {
    expect(() => evaluateLinearExpression("constructor", variables)).toThrow();
  });
});

describe("deriveLayout", () => {
  it("converts centimeters to meters and derives the panel measurements", () => {
    const layout = deriveLayout({ width: 180, height: 220, depth: 60 });
    const thickness = centimeters(WARDROBE_SPEC.geometry.panelThicknessCm);

    expect(centimeters(250)).toBe(2.5);
    expect(layout.width).toBeCloseTo(1.8);
    expect(layout.innerWidth).toBeCloseTo(1.8 - thickness * 2);
    expect(layout.bodyHeight).toBeCloseTo(2.2 - thickness);
    expect(layout.doorHeight).toBeCloseTo(2.2 - thickness * 2);
    expect(layout.slidingDoorWidth).toBeCloseTo(layout.innerWidth / 2);
    expect(layout.hingedDoorWidth).toBeLessThan(layout.slidingDoorWidth);
    expect(layout.variables.shelfLowY).toBeCloseTo(layout.bodyHeight * WARDROBE_SPEC.geometry.shelfLowRatio);
  });
});

describe("evaluateBoxParts", () => {
  it("includes only the shelves that belong to the interior layout", () => {
    const layout = deriveLayout({ width: 180, height: 220, depth: 60 });
    const ids = (interiorLayout: (typeof INTERIOR_LAYOUTS)[number]) =>
      evaluateBoxParts(layout, interiorLayout).map((part) => part.id);

    expect(ids("hanging")).not.toContain("shelf-low");
    expect(ids("mixed")).toEqual(expect.arrayContaining(["shelf-low", "shelf-high"]));
    expect(ids("mixed")).not.toContain("shelf-middle");
    expect(ids("shelves")).toEqual(expect.arrayContaining(["shelf-low", "shelf-high", "shelf-middle"]));
  });

  it("keeps every part inside the carcass for every layout at the dimension extremes", () => {
    const epsilon = 1e-6;
    for (const width of [DIMENSION_LIMITS.width.min, DIMENSION_LIMITS.width.max]) {
      for (const height of [DIMENSION_LIMITS.height.min, DIMENSION_LIMITS.height.max]) {
        for (const depth of [DIMENSION_LIMITS.depth.min, DIMENSION_LIMITS.depth.max]) {
          const layout = deriveLayout({ width, height, depth });
          for (const interiorLayout of INTERIOR_LAYOUTS) {
            for (const part of evaluateBoxParts(layout, interiorLayout)) {
              const [x, y, z] = part.position;
              const [sizeX, sizeY, sizeZ] = part.size;
              const context = `${part.id} at ${width}×${height}×${depth} (${interiorLayout})`;

              expect(Math.min(sizeX, sizeY, sizeZ), context).toBeGreaterThan(0);
              expect(Math.abs(x) + sizeX / 2, context).toBeLessThanOrEqual(layout.width / 2 + epsilon);
              expect(y - sizeY / 2, context).toBeGreaterThanOrEqual(-epsilon);
              expect(y + sizeY / 2, context).toBeLessThanOrEqual(layout.height + epsilon);
              expect(Math.abs(z) + sizeZ / 2, context).toBeLessThanOrEqual(layout.depth / 2 + epsilon);
            }
          }
        }
      }
    }
  });
});

describe("drawer block", () => {
  it("returns null without drawers and stacks drawers from the selected position", () => {
    const layout = deriveLayout({ width: 180, height: 220, depth: 60 });
    const drawer = WARDROBE_SPEC.geometry.drawer;

    expect(deriveDrawerBlock(layout, 0, "bottom")).toBeNull();
    const block = deriveDrawerBlock(layout, 3, "middle");
    expect(block?.startY).toBeCloseTo(layout.bodyHeight * drawer.middleRatio);
    expect(block?.endY).toBeCloseTo(block!.startY + block!.drawerHeight * 3);
  });

  it("fits inside the carcass for every position, count, and height extreme", () => {
    for (const height of [DIMENSION_LIMITS.height.min, DIMENSION_LIMITS.height.max]) {
      const layout = deriveLayout({ width: 180, height, depth: 60 });
      for (const position of DRAWER_POSITIONS) {
        for (let count = 1; count <= LIMITS.maxDrawerCount; count++) {
          const block = deriveDrawerBlock(layout, count, position)!;
          expect(block.startY).toBeGreaterThanOrEqual(layout.thickness);
          expect(block.endY).toBeLessThanOrEqual(layout.bodyHeight - layout.thickness);
        }
      }
    }
  });

  it("omits the middle shelf when four middle drawers occupy its compartment", () => {
    const layout = deriveLayout({ width: 180, height: 220, depth: 60 });
    const block = deriveDrawerBlock(layout, 4, "middle");
    const ids = evaluateBoxParts(layout, "shelves", block).map((part) => part.id);

    expect(ids).not.toContain("shelf-middle");
    expect(ids).toEqual(expect.arrayContaining(["shelf-low", "shelf-high", "left-side", "back"]));
  });

  it("never keeps a shelf crossing the drawers, for every layout, position, count, and dimension extreme", () => {
    for (const width of [DIMENSION_LIMITS.width.min, DIMENSION_LIMITS.width.max]) {
      for (const height of [DIMENSION_LIMITS.height.min, DIMENSION_LIMITS.height.max]) {
        const layout = deriveLayout({ width, height, depth: 60 });
        for (const interiorLayout of INTERIOR_LAYOUTS) {
          for (const position of DRAWER_POSITIONS) {
            for (let count = 1; count <= LIMITS.maxDrawerCount; count++) {
              const block = deriveDrawerBlock(layout, count, position)!;
              const all = evaluateBoxParts(layout, interiorLayout);
              const kept = evaluateBoxParts(layout, interiorLayout, block);
              const context = `${count} ${position} drawers at ${width}×${height} (${interiorLayout})`;

              expect(kept.filter((part) => part.material === "carcass"), context)
                .toEqual(all.filter((part) => part.material === "carcass"));
              for (const part of kept.filter((item) => item.material === "interior")) {
                const centerY = part.position[1];
                expect(centerY <= block.startY || centerY >= block.endY, `${part.id}: ${context}`).toBe(true);
              }
            }
          }
        }
      }
    }
  });
});
