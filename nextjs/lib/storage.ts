import { randomUUID } from "node:crypto";
import { mkdir, readFile, rename, writeFile } from "node:fs/promises";
import path from "node:path";
import {
  DEFAULT_CONFIG,
  parseWardrobeInput,
  type WardrobeConfig,
  type WardrobeInput,
} from "@/lib/wardrobe";

let writeQueue: Promise<void> = Promise.resolve();

// FORMIFY_DATA_DIR lets tests (or a deployment) use another folder. Read on every call so tests can switch it.
function dataDirectory(): string {
  return process.env.FORMIFY_DATA_DIR ?? path.join(process.cwd(), "data");
}

function dataFile(): string {
  return path.join(dataDirectory(), "configurations.json");
}

// Values written by earlier prototype iterations, mapped to their current equivalents.
const LEGACY_VALUES: Record<string, Record<string, string>> = {
  drawerPosition: { top: "middle" },
  finish: { painted: DEFAULT_CONFIG.finish },
};

function migrateLegacyValues(record: Record<string, unknown>): Record<string, unknown> {
  const migrated = { ...record };
  for (const [field, replacements] of Object.entries(LEGACY_VALUES)) {
    const value = migrated[field];
    if (typeof value === "string" && Object.hasOwn(replacements, value)) {
      migrated[field] = replacements[value];
    }
  }
  return migrated;
}

function parseStoredConfiguration(record: unknown): WardrobeConfig {
  if (typeof record === "object" && record !== null) {
    const stored = migrateLegacyValues(record as Record<string, unknown>);
    const input = parseWardrobeInput(stored);
    if (input && typeof stored.id === "string" && typeof stored.updatedAt === "string") {
      return { ...input, id: stored.id, updatedAt: stored.updatedAt };
    }
  }
  throw new Error("Configuration store contains an invalid record.");
}

async function readAll(): Promise<WardrobeConfig[]> {
  let contents: string;
  try {
    contents = await readFile(dataFile(), "utf8");
  } catch (error) {
    if (isNodeError(error) && error.code === "ENOENT") return [];
    throw error;
  }

  const parsed: unknown = JSON.parse(contents);
  if (!Array.isArray(parsed)) {
    throw new Error("Configuration store must contain a JSON array.");
  }
  return parsed.map(parseStoredConfiguration);
}

/** Runs read-modify-write operations one at a time so concurrent requests cannot overwrite each other. */
function serializeWrite<T>(operation: () => Promise<T>): Promise<T> {
  const result = writeQueue.then(operation, operation);
  writeQueue = result.then(
    () => undefined,
    () => undefined,
  );
  return result;
}

async function writeAll(configurations: WardrobeConfig[]): Promise<void> {
  await mkdir(dataDirectory(), { recursive: true });
  const temporaryFile = `${dataFile()}.${randomUUID()}.tmp`;
  await writeFile(temporaryFile, `${JSON.stringify(configurations, null, 2)}\n`, "utf8");
  await rename(temporaryFile, dataFile());
}

export async function listConfigurations(): Promise<WardrobeConfig[]> {
  const configurations = await readAll();
  return configurations.sort((first, second) => second.updatedAt.localeCompare(first.updatedAt));
}

export async function getConfiguration(id: string): Promise<WardrobeConfig | null> {
  const configurations = await readAll();
  return configurations.find((configuration) => configuration.id === id) ?? null;
}

export function createConfiguration(input: WardrobeInput): Promise<WardrobeConfig> {
  return serializeWrite(async () => {
    const configurations = await readAll();
    const configuration: WardrobeConfig = {
      ...input,
      id: randomUUID(),
      updatedAt: new Date().toISOString(),
    };
    configurations.push(configuration);
    await writeAll(configurations);
    return configuration;
  });
}

/** Replaces the editable fields of an existing record. Returns `null` when the ID is unknown. */
export function updateConfiguration(id: string, input: WardrobeInput): Promise<WardrobeConfig | null> {
  return serializeWrite(async () => {
    const configurations = await readAll();
    const index = configurations.findIndex((configuration) => configuration.id === id);
    if (index === -1) return null;
    const configuration: WardrobeConfig = {
      ...input,
      id,
      updatedAt: new Date().toISOString(),
    };
    configurations[index] = configuration;
    await writeAll(configurations);
    return configuration;
  });
}

export function deleteConfiguration(id: string): Promise<boolean> {
  return serializeWrite(async () => {
    const configurations = await readAll();
    const remaining = configurations.filter((configuration) => configuration.id !== id);
    if (remaining.length === configurations.length) return false;
    await writeAll(remaining);
    return true;
  });
}

function isNodeError(error: unknown): error is NodeJS.ErrnoException {
  return error instanceof Error && "code" in error && typeof error.code === "string";
}
