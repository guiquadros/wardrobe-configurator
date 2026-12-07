import { NextResponse } from "next/server";
import { createConfiguration, listConfigurations } from "@/lib/storage";
import { readWardrobeInput, serverErrorResponse } from "./http";

// The file store uses Node's filesystem API (`node:fs`), which the Edge runtime does not provide.
export const runtime = "nodejs";

/** GET /api/configurations — lists saved configurations, newest first. */
export async function GET() {
  try {
    const configurations = await listConfigurations();
    return NextResponse.json({ configurations });
  } catch (error) {
    return serverErrorResponse("Saved configurations could not be read.", error);
  }
}

/** POST /api/configurations — validates and saves a new configuration. */
export async function POST(request: Request) {
  const input = await readWardrobeInput(request);
  if (input instanceof Response) return input;

  try {
    const configuration = await createConfiguration(input);
    return NextResponse.json({ configuration }, { status: 201 });
  } catch (error) {
    return serverErrorResponse("Configuration could not be saved.", error);
  }
}
