import { writeFile } from "node:fs/promises";
import path from "node:path";
import { describe, expect, it, vi } from "vitest";
import * as collection from "@/app/api/configurations/route";
import * as item from "@/app/api/configurations/[id]/route";
import type { WardrobeConfig } from "@/lib/wardrobe";
import { validInput, withTemporaryDataDirectory } from "./helpers";

// Route Handlers are plain functions over the web `Request`/`Response` types, so they can be called directly.

const dataDirectory = withTemporaryDataDirectory();
const BASE_URL = "http://localhost/api/configurations";

function jsonRequest(method: "POST" | "PUT", body: unknown, url = BASE_URL): Request {
  return new Request(url, {
    method,
    headers: { "Content-Type": "application/json" },
    body: typeof body === "string" ? body : JSON.stringify(body),
  });
}

function context(id: string) {
  return { params: Promise.resolve({ id }) };
}

async function createDesign(name = "Route test"): Promise<WardrobeConfig> {
  const response = await collection.POST(jsonRequest("POST", validInput({ name })));
  return ((await response.json()) as { configuration: WardrobeConfig }).configuration;
}

describe("/api/configurations", () => {
  it("GET lists saved configurations", async () => {
    const empty = await collection.GET();
    expect(empty.status).toBe(200);
    await expect(empty.json()).resolves.toEqual({ configurations: [] });

    const created = await createDesign();
    await expect((await collection.GET()).json()).resolves.toEqual({ configurations: [created] });
  });

  it("POST returns 201 with the stored configuration, without unknown fields", async () => {
    const response = await collection.POST(jsonRequest("POST", { ...validInput({ name: " Studio " }), admin: true }));

    expect(response.status).toBe(201);
    const { configuration } = (await response.json()) as { configuration: WardrobeConfig };
    expect(configuration).toMatchObject({ ...validInput(), name: "Studio" });
    expect(configuration).not.toHaveProperty("admin");
  });

  it("POST returns 400 for malformed JSON", async () => {
    const response = await collection.POST(jsonRequest("POST", "{not json"));

    expect(response.status).toBe(400);
    await expect(response.json()).resolves.toEqual({ error: "Request body must be valid JSON." });
  });

  it("POST returns 400 for a configuration outside the recipe rules", async () => {
    const response = await collection.POST(jsonRequest("POST", validInput({ drawerCount: 99 })));

    expect(response.status).toBe(400);
    await expect(response.json()).resolves.toMatchObject({ error: expect.stringContaining("invalid") });
  });

  it("GET returns 500 with a generic message when the store is corrupt", async () => {
    const consoleError = vi.spyOn(console, "error").mockImplementation(() => {});
    await writeFile(path.join(dataDirectory(), "configurations.json"), "corrupt");

    const response = await collection.GET();

    expect(response.status).toBe(500);
    await expect(response.json()).resolves.toEqual({ error: "Saved configurations could not be read." });
    expect(consoleError).toHaveBeenCalled();
    consoleError.mockRestore();
  });
});

describe("/api/configurations/[id]", () => {
  it("GET returns one configuration, or 404", async () => {
    const created = await createDesign();

    const found = await item.GET(new Request(`${BASE_URL}/${created.id}`), context(created.id));
    expect(found.status).toBe(200);
    await expect(found.json()).resolves.toEqual({ configuration: created });

    const missing = await item.GET(new Request(`${BASE_URL}/missing`), context("missing"));
    expect(missing.status).toBe(404);
    await expect(missing.json()).resolves.toEqual({ error: "Configuration was not found." });
  });

  it("PUT replaces a configuration and keeps its id", async () => {
    const created = await createDesign();

    const response = await item.PUT(
      jsonRequest("PUT", validInput({ name: "Updated", finish: "ash" }), `${BASE_URL}/${created.id}`),
      context(created.id),
    );

    expect(response.status).toBe(200);
    await expect(response.json()).resolves.toMatchObject({
      configuration: { id: created.id, name: "Updated", finish: "ash" },
    });
  });

  it("PUT returns 404 for an unknown id and 400 for an invalid body", async () => {
    const created = await createDesign();

    const missing = await item.PUT(jsonRequest("PUT", validInput(), `${BASE_URL}/missing`), context("missing"));
    expect(missing.status).toBe(404);

    const invalid = await item.PUT(
      jsonRequest("PUT", validInput({ finish: "pine" }), `${BASE_URL}/${created.id}`),
      context(created.id),
    );
    expect(invalid.status).toBe(400);
    await expect((await item.GET(new Request(`${BASE_URL}/${created.id}`), context(created.id))).json())
      .resolves.toEqual({ configuration: created });
  });

  it("DELETE removes a configuration, then returns 404", async () => {
    const created = await createDesign();
    const remove = () => item.DELETE(new Request(`${BASE_URL}/${created.id}`, { method: "DELETE" }), context(created.id));

    const first = await remove();
    expect(first.status).toBe(200);
    await expect(first.json()).resolves.toEqual({ deleted: true });

    expect((await remove()).status).toBe(404);
  });
});
