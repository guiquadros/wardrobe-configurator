import wardrobeSpecification from "../../shared/wardrobe-spec.json";

export const WARDROBE_SPEC = wardrobeSpecification;
export const CONFIG_VERSION = WARDROBE_SPEC.schemaVersion;
export const DIMENSION_LIMITS = WARDROBE_SPEC.dimensions;
export const LIMITS = WARDROBE_SPEC.limits;
export const FINISHES = WARDROBE_SPEC.finishes;
export const ACCENT_COLORS = WARDROBE_SPEC.accentColors;
export const DOOR_STYLES = WARDROBE_SPEC.options.doorStyles;
export const MIRROR_OPTIONS = WARDROBE_SPEC.options.mirrors;
export const INTERIOR_LAYOUTS = WARDROBE_SPEC.options.interiorLayouts;
export const DRAWER_POSITIONS = WARDROBE_SPEC.options.drawerPositions;

// JSON imports are typed with widened `string` values, so the allowed values are
// enforced at runtime by `parseWardrobeInput` rather than by literal union types.
export type FinishSpecification = (typeof FINISHES)[number];
export type Finish = FinishSpecification["id"];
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
  ...WARDROBE_SPEC.defaults,
};

export function getFinishSpecification(finishId: Finish): FinishSpecification {
  return FINISHES.find((finish) => finish.id === finishId) ?? FINISHES[0];
}

/**
 * Validates untrusted data (an HTTP body or a stored record) and returns a new object
 * that contains only the known configuration fields, with the name trimmed.
 * Returns `null` when any field is missing or outside the shared recipe's rules.
 */
export function parseWardrobeInput(value: unknown): WardrobeInput | null {
  if (typeof value !== "object" || value === null) return null;
  const input = value as Record<string, unknown>;
  const name = typeof input.name === "string" ? input.name.trim() : "";

  const isValid =
    input.version === CONFIG_VERSION &&
    name.length > 0 &&
    name.length <= LIMITS.nameMaxLength &&
    isInRange(input.width, DIMENSION_LIMITS.width.min, DIMENSION_LIMITS.width.max) &&
    isInRange(input.height, DIMENSION_LIMITS.height.min, DIMENSION_LIMITS.height.max) &&
    isInRange(input.depth, DIMENSION_LIMITS.depth.min, DIMENSION_LIMITS.depth.max) &&
    FINISHES.some((finish) => finish.id === input.finish) &&
    ACCENT_COLORS.some((color) => color.value === input.accentColor) &&
    DOOR_STYLES.some((style) => style === input.doorStyle) &&
    MIRROR_OPTIONS.some((mirror) => mirror === input.mirror) &&
    INTERIOR_LAYOUTS.some((layout) => layout === input.interiorLayout) &&
    Number.isInteger(input.drawerCount) &&
    (input.drawerCount as number) >= 0 &&
    (input.drawerCount as number) <= LIMITS.maxDrawerCount &&
    DRAWER_POSITIONS.some((position) => position === input.drawerPosition);
  if (!isValid) return null;

  return {
    version: CONFIG_VERSION,
    name,
    width: input.width as number,
    height: input.height as number,
    depth: input.depth as number,
    finish: input.finish as Finish,
    accentColor: input.accentColor as AccentColor,
    doorStyle: input.doorStyle as DoorStyle,
    mirror: input.mirror as MirrorOption,
    interiorLayout: input.interiorLayout as InteriorLayout,
    drawerCount: input.drawerCount as number,
    drawerPosition: input.drawerPosition as DrawerPosition,
  };
}

/** Returns the editable fields of a saved configuration (drops `id` and `updatedAt`). */
export function toWardrobeInput(config: WardrobeConfig): WardrobeInput {
  return {
    version: config.version,
    name: config.name,
    width: config.width,
    height: config.height,
    depth: config.depth,
    finish: config.finish,
    accentColor: config.accentColor,
    doorStyle: config.doorStyle,
    mirror: config.mirror,
    interiorLayout: config.interiorLayout,
    drawerCount: config.drawerCount,
    drawerPosition: config.drawerPosition,
  };
}

export function isSameInput(first: WardrobeInput, second: WardrobeInput): boolean {
  return (Object.keys(first) as Array<keyof WardrobeInput>).every((key) => first[key] === second[key]);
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
