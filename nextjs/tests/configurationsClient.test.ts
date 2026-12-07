import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import * as collection from "@/app/api/configurations/route";
import * as item from "@/app/api/configurations/[id]/route";
import { configurationsClient } from "@/lib/configurationsClient";
import { validInput, withTemporaryDataDirectory } from "./helpers";

// The browser client is exercised end to end without a server: `fetch` is replaced by a small
// in-process router that calls the real Route Handlers, which use the real storage in a temp folder.

withTemporaryDataDirectory();

const ITEM_PATH = /^\/api\/configurations\/([^/]+)$/;

async function routeToHandlers(input: RequestInfo | URL, init?: RequestInit): Promise<Response> {
  const request = new Request(new URL(String(input), "http://localhost"), init);
  const { pathname } = new URL(request.url);
  const itemMatch = ITEM_PATH.exec(pathname);

  if (itemMatch) {
    const context = { params: Promise.resolve({ id: decodeURIComponent(itemMatch[1]) }) };
    if (request.method === "GET") return item.GET(request, context);
    if (request.method === "PUT") return item.PUT(request, context);
    if (request.method === "DELETE") return item.DELETE(request, context);
  } else if (pathname === "/api/configurations") {
    if (request.method === "GET") return collection.GET();
    if (request.method === "POST") return collection.POST(request);
  }
  return new Response(null, { status: 405 });
}

const fetchMock = vi.fn(routeToHandlers);

beforeEach(() => {
  fetchMock.mockClear();
  vi.stubGlobal("fetch", fetchMock);
});

afterEach(() => {
  vi.unstubAllGlobals();
});

describe("configurationsClient", () => {
  it("creates, lists, updates, and removes designs through the API", async () => {
    const created = await configurationsClient.create(validInput({ name: "Client test" }));
    expect(created.name).toBe("Client test");
    await expect(configurationsClient.list()).resolves.toEqual([created]);

    const updated = await configurationsClient.update(created.id, validInput({ name: "Client test v2" }));
    expect(updated).toMatchObject({ id: created.id, name: "Client test v2" });

    await configurationsClient.remove(created.id);
    await expect(configurationsClient.list()).resolves.toEqual([]);
  });

  it("uses the documented HTTP verbs, URLs, and JSON headers", async () => {
    const created = await configurationsClient.create(validInput());
    await configurationsClient.update(created.id, validInput());
    await configurationsClient.remove(created.id);

    const calls = fetchMock.mock.calls.map(([url, init]) => `${init?.method ?? "GET"} ${String(url)}`);
    expect(calls).toEqual([
      "POST /api/configurations",
      `PUT /api/configurations/${created.id}`,
      `DELETE /api/configurations/${created.id}`,
    ]);
    expect(fetchMock.mock.calls[0][1]).toMatchObject({
      cache: "no-store",
      headers: { "Content-Type": "application/json" },
    });
  });

  it("encodes ids in the URL", async () => {
    await expect(configurationsClient.remove("a/b c")).rejects.toThrow();

    expect(String(fetchMock.mock.calls[0][0])).toBe("/api/configurations/a%2Fb%20c");
  });

  it("throws the server's error message", async () => {
    await expect(configurationsClient.remove("missing")).rejects.toThrow("Configuration was not found.");
    await expect(configurationsClient.create(validInput({ drawerCount: 99 }))).rejects.toThrow("invalid");
  });

  it("falls back to a generic message when the response is not JSON", async () => {
    fetchMock.mockImplementationOnce(async () => new Response("<html>Bad gateway</html>", { status: 502 }));

    await expect(configurationsClient.list()).rejects.toThrow("Could not load saved designs.");
  });
});
