import { describe, expect, it } from "vitest";
import {
  ACCENT_COLORS,
  CONFIG_VERSION,
  DEFAULT_CONFIG,
  DIMENSION_LIMITS,
  estimatePrice,
  FINISHES,
  getFinishSpecification,
  isSameInput,
  LIMITS,
  parseWardrobeInput,
  toWardrobeInput,
  type WardrobeConfig,
  type WardrobeInput,
} from "@/lib/wardrobe";
import { validInput } from "./helpers";

describe("parseWardrobeInput", () => {
  it("accepts the recipe defaults", () => {
    expect(parseWardrobeInput(validInput())).toEqual(DEFAULT_CONFIG);
  });

  it("returns a new object without unknown fields and with a trimmed name", () => {
    const body = { ...validInput({ name: "  Hallway  " }), id: "client-chosen", injected: "<script>" };

    const parsed = parseWardrobeInput(body);

    expect(parsed).not.toBe(body);
    expect(parsed).toEqual(validInput({ name: "Hallway" }));
    expect(parsed).not.toHaveProperty("id");
    expect(parsed).not.toHaveProperty("injected");
  });

  it("accepts every finish, accent color, and the dimension and drawer boundaries", () => {
    for (const finish of FINISHES) {
      expect(parseWardrobeInput(validInput({ finish: finish.id }))).not.toBeNull();
    }
    for (const color of ACCENT_COLORS) {
      expect(parseWardrobeInput(validInput({ accentColor: color.value }))).not.toBeNull();
    }
    expect(parseWardrobeInput(validInput({
      width: DIMENSION_LIMITS.width.min,
      height: DIMENSION_LIMITS.height.max,
      depth: DIMENSION_LIMITS.depth.min,
      drawerCount: LIMITS.maxDrawerCount,
      name: "x".repeat(LIMITS.nameMaxLength),
    }))).not.toBeNull();
  });

  it.each([
    ["an unknown schema version", { version: CONFIG_VERSION + 1 }],
    ["an empty name", { name: "" }],
    ["a blank name", { name: "   " }],
    ["a name that is too long", { name: "x".repeat(LIMITS.nameMaxLength + 1) }],
    ["a width below the minimum", { width: DIMENSION_LIMITS.width.min - 1 }],
    ["a width above the maximum", { width: DIMENSION_LIMITS.width.max + 1 }],
    ["a height outside the range", { height: DIMENSION_LIMITS.height.max + 1 }],
    ["a depth outside the range", { depth: DIMENSION_LIMITS.depth.min - 1 }],
    ["a numeric string", { width: "180" }],
    ["NaN", { depth: Number.NaN }],
    ["an unknown finish", { finish: "pine" }],
    ["an accent color outside the palette", { accentColor: "#000000" }],
    ["an unknown door style", { doorStyle: "folding" }],
    ["an unknown mirror option", { mirror: "top" }],
    ["an unknown interior layout", { interiorLayout: "empty" }],
    ["a negative drawer count", { drawerCount: -1 }],
    ["too many drawers", { drawerCount: LIMITS.maxDrawerCount + 1 }],
    ["a fractional drawer count", { drawerCount: 1.5 }],
    ["a legacy drawer position", { drawerPosition: "top" }],
  ])("rejects %s", (_reason, change) => {
    expect(parseWardrobeInput({ ...validInput(), ...change })).toBeNull();
  });

  it("rejects a missing field", () => {
    const withoutMirror: Partial<WardrobeInput> = validInput();
    delete withoutMirror.mirror;

    expect(parseWardrobeInput(withoutMirror)).toBeNull();
  });

  it.each([null, undefined, "text", 42, []])("rejects %j", (value) => {
    expect(parseWardrobeInput(value)).toBeNull();
  });
});

describe("toWardrobeInput and isSameInput", () => {
  const saved: WardrobeConfig = { ...validInput(), id: "abc", updatedAt: "2026-12-07T00:00:00.000Z" };

  it("drops the server-owned fields", () => {
    expect(toWardrobeInput(saved)).toEqual(validInput());
  });

  it("compares every editable field", () => {
    expect(isSameInput(toWardrobeInput(saved), validInput())).toBe(true);
    expect(isSameInput(validInput(), validInput({ width: DEFAULT_CONFIG.width + 5 }))).toBe(false);
    expect(isSameInput(validInput(), validInput({ name: "Other" }))).toBe(false);
  });
});

describe("getFinishSpecification", () => {
  it("returns the requested finish or falls back to the first one", () => {
    expect(getFinishSpecification("walnut").id).toBe("walnut");
    expect(getFinishSpecification("unknown")).toBe(FINISHES[0]);
  });
});

describe("estimatePrice", () => {
  it("rounds the illustrative formula to tens", () => {
    // 790 + 180 × 220 × 0.055 + 2 drawers × 125 + right mirror 230 = 3448 → 3450
    expect(estimatePrice({ width: 180, height: 220, drawerCount: 2, doorStyle: "hinged", mirror: "right" })).toBe(3450);
  });

  it("adds sliding doors and a full mirror", () => {
    const base = { width: 180, height: 220, drawerCount: 0 };

    expect(estimatePrice({ ...base, doorStyle: "sliding", mirror: "none" }) - estimatePrice({ ...base, doorStyle: "hinged", mirror: "none" })).toBe(280);
    expect(estimatePrice({ ...base, doorStyle: "hinged", mirror: "full" }) - estimatePrice({ ...base, doorStyle: "hinged", mirror: "none" })).toBe(420);
  });
});
