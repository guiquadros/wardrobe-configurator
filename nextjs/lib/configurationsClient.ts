import type { WardrobeConfig, WardrobeInput } from "@/lib/wardrobe";

// Browser-side wrapper around the configuration Route Handlers. It keeps URLs, HTTP verbs,
// and error parsing in one place so React components only deal with typed results.

// Set NEXT_PUBLIC_CONFIGURATIONS_API_URL (see .env.example) to use an API on another host; by default the
// browser calls this app's own Route Handlers. Next.js inlines NEXT_PUBLIC_* values at build time.
const BASE_URL = (process.env.NEXT_PUBLIC_CONFIGURATIONS_API_URL || "/api/configurations").replace(/\/+$/, "");

function getErrorMessage(payload: unknown): string | null {
  if (
    typeof payload === "object" &&
    payload !== null &&
    "error" in payload &&
    typeof payload.error === "string"
  ) {
    return payload.error;
  }
  return null;
}

async function request<T>(url: string, init: RequestInit, fallbackError: string): Promise<T> {
  const response = await fetch(url, { cache: "no-store", ...init });
  const payload: unknown = await response.json().catch(() => null);
  if (!response.ok) {
    throw new Error(getErrorMessage(payload) ?? fallbackError);
  }
  return payload as T;
}

function sendJson(method: "POST" | "PUT", input: WardrobeInput): RequestInit {
  return {
    method,
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(input),
  };
}

function itemUrl(id: string): string {
  return `${BASE_URL}/${encodeURIComponent(id)}`;
}

export const configurationsClient = {
  async list(signal?: AbortSignal): Promise<WardrobeConfig[]> {
    const payload = await request<{ configurations: WardrobeConfig[] }>(
      BASE_URL,
      { signal },
      "Could not load saved designs.",
    );
    return payload.configurations;
  },

  async create(input: WardrobeInput): Promise<WardrobeConfig> {
    const payload = await request<{ configuration: WardrobeConfig }>(
      BASE_URL,
      sendJson("POST", input),
      "Could not save this design.",
    );
    return payload.configuration;
  },

  async update(id: string, input: WardrobeInput): Promise<WardrobeConfig> {
    const payload = await request<{ configuration: WardrobeConfig }>(
      itemUrl(id),
      sendJson("PUT", input),
      "Could not update this design.",
    );
    return payload.configuration;
  },

  async remove(id: string): Promise<void> {
    await request<{ deleted: true }>(itemUrl(id), { method: "DELETE" }, "Could not delete this design.");
  },
};
