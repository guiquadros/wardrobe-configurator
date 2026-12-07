import { mkdtemp, rm } from "node:fs/promises";
import { tmpdir } from "node:os";
import path from "node:path";
import { afterEach, beforeEach } from "vitest";
import { DEFAULT_CONFIG, type WardrobeInput } from "@/lib/wardrobe";

/** A valid configuration (the recipe defaults) that tests can modify freely. */
export function validInput(changes: Partial<WardrobeInput> = {}): WardrobeInput {
  return { ...DEFAULT_CONFIG, ...changes };
}

/**
 * Points `lib/storage.ts` at a fresh temporary folder for every test and deletes it afterwards.
 * Returns a getter because the folder changes per test.
 */
export function withTemporaryDataDirectory(): () => string {
  let directory = "";

  beforeEach(async () => {
    directory = await mkdtemp(path.join(tmpdir(), "formify-test-"));
    process.env.FORMIFY_DATA_DIR = directory;
  });

  afterEach(async () => {
    delete process.env.FORMIFY_DATA_DIR;
    await rm(directory, { recursive: true, force: true });
  });

  return () => directory;
}
