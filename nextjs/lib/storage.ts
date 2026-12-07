import { randomUUID } from "node:crypto";
import { mkdir, readFile, rename, writeFile } from "node:fs/promises";
import path from "node:path";
import {
  isWardrobeInput,
  type WardrobeConfig,
  type WardrobeInput,
} from "@/lib/wardrobe";

const dataDirectory = path.join(process.cwd(), "data");
const dataFile = path.join(dataDirectory, "configurations.json");
let writeQueue: Promise<void> = Promise.resolve();

async function readAll(): Promise<WardrobeConfig[]> {
  let contents: string;
  try {
    contents = await readFile(dataFile, "utf8");
  } catch (error) {
    if (isNodeError(error) && error.code === "ENOENT") return [];
    throw error;
  }

  const parsed: unknown = JSON.parse(contents);
  if (!Array.isArray(parsed)) {
    throw new Error("Configuration store must contain a JSON array.");
  }

  const normalized = parsed.map((record: unknown) => {
    if (
      typeof record === "object" &&
      record !== null &&
      "drawerPosition" in record &&
      record.drawerPosition === "top"
    ) {
      return { ...record, drawerPosition: "middle" };
    }

    return record;
  });

  for (const record of normalized) {
    if (
      typeof record !== "object" ||
      record === null ||
      typeof record.id !== "string" ||
      typeof record.updatedAt !== "string" ||
      !isWardrobeInput(record)
    ) {
      throw new Error("Configuration store contains an invalid record.");
    }
  }
  return normalized as WardrobeConfig[];
}

function serializeWrite<T>(operation: () => Promise<T>): Promise<T> {
  const result = writeQueue.then(operation, operation);
  writeQueue = result.then(
    () => undefined,
    () => undefined,
  );
  return result;
}

async function writeAll(configurations: WardrobeConfig[]): Promise<void> {
  await mkdir(dataDirectory, { recursive: true });
  const temporaryFile = `${dataFile}.${randomUUID()}.tmp`;
  await writeFile(temporaryFile, `${JSON.stringify(configurations, null, 2)}\n`, "utf8");
  await rename(temporaryFile, dataFile);
}

export async function listConfigurations(): Promise<WardrobeConfig[]> {
  return readAll().then((items) =>
    items.sort((first, second) => second.updatedAt.localeCompare(first.updatedAt)),
  );
}

export function createConfiguration(input: WardrobeInput): Promise<WardrobeConfig> {
  return serializeWrite(async () => {
    const configurations = await readAll();
    const configuration: WardrobeConfig = {
      ...input,
      name: input.name.trim(),
      id: randomUUID(),
      updatedAt: new Date().toISOString(),
    };
    configurations.push(configuration);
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
