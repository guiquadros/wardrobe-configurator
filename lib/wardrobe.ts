export const CONFIG_VERSION = 1 as const;

export const DIMENSION_LIMITS = {
  width: { min: 100, max: 300, step: 5, label: "Width" },
  height: { min: 180, max: 260, step: 5, label: "Height" },
  depth: { min: 45, max: 80, step: 1, label: "Depth" },
} as const;

export const FINISHES = ["oak", "walnut", "painted"] as const;
export const ACCENT_COLORS = [
  { name: "Chalk", value: "#e9e3d8" },
  { name: "Sage", value: "#89917a" },
  { name: "Terracotta", value: "#bc7254" },
  { name: "Ink", value: "#39434a" },
] as const;
export const DOOR_STYLES = ["hinged", "sliding"] as const;
export const MIRROR_OPTIONS = ["none", "full", "left", "right"] as const;
export const INTERIOR_LAYOUTS = ["hanging", "shelves", "mixed"] as const;
export const DRAWER_POSITIONS = ["bottom", "middle", "top"] as const;

export type Finish = (typeof FINISHES)[number];
export type AccentColor = (typeof ACCENT_COLORS)[number]["value"];
export type DoorStyle = (typeof DOOR_STYLES)[number];
export type MirrorOption = (typeof MIRROR_OPTIONS)[number];
export type InteriorLayout = (typeof INTERIOR_LAYOUTS)[number];
export type DrawerPosition = (typeof DRAWER_POSITIONS)[number];

export type WardrobeConfig = {
  version: typeof CONFIG_VERSION;
  id: string;
  name: string;
  width: number;
  height: number;
  depth: number;
  finish: Finish;
  accentColor: AccentColor;
  doorStyle: DoorStyle;
  mirror: MirrorOption;
  interiorLayout: InteriorLayout;
  drawerCount: number;
  drawerPosition: DrawerPosition;
  updatedAt: string;
};

export type WardrobeInput = Omit<WardrobeConfig, "id" | "updatedAt">;

export const DEFAULT_CONFIG: WardrobeInput = {
  version: CONFIG_VERSION,
  name: "Sunday morning",
  width: 180,
  height: 220,
  depth: 60,
  finish: "oak",
  accentColor: "#e9e3d8",
  doorStyle: "hinged",
  mirror: "right",
  interiorLayout: "mixed",
  drawerCount: 2,
  drawerPosition: "bottom",
};

export function isWardrobeInput(value: unknown): value is WardrobeInput {
  if (typeof value !== "object" || value === null) return false;
  const input = value as Record<string, unknown>;
  const colorIsValid = ACCENT_COLORS.some((color) => color.value === input.accentColor);

  return (
    input.version === CONFIG_VERSION &&
    typeof input.name === "string" &&
    input.name.trim().length > 0 &&
    input.name.trim().length <= 48 &&
    isInRange(input.width, DIMENSION_LIMITS.width.min, DIMENSION_LIMITS.width.max) &&
    isInRange(input.height, DIMENSION_LIMITS.height.min, DIMENSION_LIMITS.height.max) &&
    isInRange(input.depth, DIMENSION_LIMITS.depth.min, DIMENSION_LIMITS.depth.max) &&
    FINISHES.some((finish) => finish === input.finish) &&
    colorIsValid &&
    DOOR_STYLES.some((style) => style === input.doorStyle) &&
    MIRROR_OPTIONS.some((mirror) => mirror === input.mirror) &&
    INTERIOR_LAYOUTS.some((layout) => layout === input.interiorLayout) &&
    Number.isInteger(input.drawerCount) &&
    typeof input.drawerCount === "number" &&
    input.drawerCount >= 0 &&
    input.drawerCount <= 4 &&
    DRAWER_POSITIONS.some((position) => position === input.drawerPosition)
  );
}

function isInRange(value: unknown, min: number, max: number): value is number {
  return typeof value === "number" && Number.isFinite(value) && value >= min && value <= max;
}

export function estimatePrice(config: Pick<WardrobeInput, "width" | "height" | "drawerCount" | "doorStyle" | "mirror">): number {
  const body = 790 + config.width * config.height * 0.055;
  const drawers = config.drawerCount * 125;
  const doors = config.doorStyle === "sliding" ? 280 : 0;
  const mirror = config.mirror === "none" ? 0 : config.mirror === "full" ? 420 : 230;
  return Math.round((body + drawers + doors + mirror) / 10) * 10;
}
