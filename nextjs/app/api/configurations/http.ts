import { NextResponse } from "next/server";
import { parseWardrobeInput, type WardrobeInput } from "@/lib/wardrobe";

// Colocated helper for the two configuration route files. Only `route.ts` files are
// exposed as endpoints, so this module is not reachable over HTTP.

export function errorResponse(message: string, status: number): NextResponse {
  return NextResponse.json({ error: message }, { status });
}

/** Logs the real cause on the server and returns a generic 500 response to the client. */
export function serverErrorResponse(message: string, error: unknown): NextResponse {
  console.error(message, error);
  return errorResponse(message, 500);
}

/** Reads a JSON request body and validates it. Returns the clean input or a ready-to-send 400 response. */
export async function readWardrobeInput(request: Request): Promise<WardrobeInput | NextResponse> {
  let body: unknown;
  try {
    body = await request.json();
  } catch {
    return errorResponse("Request body must be valid JSON.", 400);
  }

  return parseWardrobeInput(body)
    ?? errorResponse("Configuration is invalid. Check its name, dimensions, and selected options.", 400);
}
