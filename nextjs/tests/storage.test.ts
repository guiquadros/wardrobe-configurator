import { readdir, readFile, writeFile } from "node:fs/promises";
import path from "node:path";
import { afterEach, describe, expect, it, vi } from "vitest";
import {
  createConfiguration,
  deleteConfiguration,
  getConfiguration,
  listConfigurations,
  updateConfiguration,
} from "@/lib/storage";
import { DEFAULT_CONFIG } from "@/lib/wardrobe";
import { withTemporaryDataDirectory, validInput } from "./helpers";

const dataDirectory = withTemporaryDataDirectory();
const storeFile = () => path.join(dataDirectory(), "configurations.json");

afterEach(() => {
  vi.useRealTimers();
});

describe("storage", () => {
  it("returns an empty list before the store file exists", async () => {
    await expect(listConfigurations()).resolves.toEqual([]);
  });

  it("creates a record with a server-owned id and timestamp and writes it to disk", async () => {
    const created = await createConfiguration(validInput());

    expect(created).toMatchObject(validInput());
    expect(created.id).toMatch(/^[0-9a-f-]{36}$/);
    expect(Number.isNaN(Date.parse(created.updatedAt))).toBe(false);
    expect(JSON.parse(await readFile(storeFile(), "utf8"))).toEqual([created]);
  });

  it("lists the most recently updated records first", async () => {
    vi.useFakeTimers({ toFake: ["Date"] });
    vi.setSystemTime(new Date("2026-12-01T10:00:00Z"));
    const older = await createConfiguration(validInput({ name: "Older" }));
    vi.setSystemTime(new Date("2026-12-02T10:00:00Z"));
    const newer = await createConfiguration(validInput({ name: "Newer" }));

    expect((await listConfigurations()).map((item) => item.id)).toEqual([newer.id, older.id]);

    vi.setSystemTime(new Date("2026-12-03T10:00:00Z"));
    await updateConfiguration(older.id, validInput({ name: "Older, edited" }));

    expect((await listConfigurations()).map((item) => item.id)).toEqual([older.id, newer.id]);
  });

  it("gets a record by id, or null when it does not exist", async () => {
    const created = await createConfiguration(validInput());

    await expect(getConfiguration(created.id)).resolves.toEqual(created);
    await expect(getConfiguration("missing")).resolves.toBeNull();
  });

  it("replaces a record on update, keeping its id", async () => {
    const created = await createConfiguration(validInput());

    const updated = await updateConfiguration(created.id, validInput({ name: "Updated", drawerCount: 0 }));

    expect(updated).toMatchObject({ id: created.id, name: "Updated", drawerCount: 0 });
    await expect(listConfigurations()).resolves.toEqual([updated]);
    await expect(updateConfiguration("missing", validInput())).resolves.toBeNull();
  });

  it("deletes a record and reports whether it existed", async () => {
    const created = await createConfiguration(validInput());

    await expect(deleteConfiguration(created.id)).resolves.toBe(true);
    await expect(deleteConfiguration(created.id)).resolves.toBe(false);
    await expect(listConfigurations()).resolves.toEqual([]);
  });

  it("does not lose writes when requests run concurrently", async () => {
    const names = Array.from({ length: 20 }, (_, index) => `Design ${index}`);

    await Promise.all(names.map((name) => createConfiguration(validInput({ name }))));

    const stored = await listConfigurations();
    expect(stored).toHaveLength(names.length);
    expect(stored.map((item) => item.name).sort()).toEqual([...names].sort());
  });

  it("leaves no temporary files behind", async () => {
    await createConfiguration(validInput());
    await createConfiguration(validInput());

    await expect(readdir(dataDirectory())).resolves.toEqual(["configurations.json"]);
  });

  it("migrates values written by earlier prototype versions", async () => {
    const legacy = {
      ...validInput(),
      finish: "painted",
      drawerPosition: "top",
      id: "legacy",
      updatedAt: "2026-12-01T00:00:00.000Z",
    };
    await writeFile(storeFile(), JSON.stringify([legacy]));

    const [migrated] = await listConfigurations();

    expect(migrated).toMatchObject({ id: "legacy", finish: DEFAULT_CONFIG.finish, drawerPosition: "middle" });
  });

  it("fails loudly instead of dropping invalid records", async () => {
    await writeFile(storeFile(), JSON.stringify([{ ...validInput(), width: 9999, id: "bad", updatedAt: "x" }]));
    await expect(listConfigurations()).rejects.toThrow("invalid record");

    await writeFile(storeFile(), JSON.stringify({ configurations: [] }));
    await expect(listConfigurations()).rejects.toThrow("JSON array");
  });
});
