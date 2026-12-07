import { NextResponse } from "next/server";
import { deleteConfiguration, getConfiguration, updateConfiguration } from "@/lib/storage";
import { errorResponse, readWardrobeInput, serverErrorResponse } from "../http";

export const runtime = "nodejs";

// `[id]` is a dynamic segment: `/api/configurations/abc` calls these handlers with `params.id === "abc"`.
type RouteContext = { params: Promise<{ id: string }> };

const NOT_FOUND = "Configuration was not found.";

/** GET /api/configurations/:id — returns one saved configuration. */
export async function GET(_request: Request, { params }: RouteContext) {
  const { id } = await params;
  try {
    const configuration = await getConfiguration(id);
    if (!configuration) return errorResponse(NOT_FOUND, 404);
    return NextResponse.json({ configuration });
  } catch (error) {
    return serverErrorResponse("Configuration could not be read.", error);
  }
}

/** PUT /api/configurations/:id — replaces a saved configuration with a new valid version. */
export async function PUT(request: Request, { params }: RouteContext) {
  const { id } = await params;
  const input = await readWardrobeInput(request);
  if (input instanceof Response) return input;

  try {
    const configuration = await updateConfiguration(id, input);
    if (!configuration) return errorResponse(NOT_FOUND, 404);
    return NextResponse.json({ configuration });
  } catch (error) {
    return serverErrorResponse("Configuration could not be updated.", error);
  }
}

/** DELETE /api/configurations/:id — removes a saved configuration. */
export async function DELETE(_request: Request, { params }: RouteContext) {
  const { id } = await params;
  try {
    const deleted = await deleteConfiguration(id);
    if (!deleted) return errorResponse(NOT_FOUND, 404);
    return NextResponse.json({ deleted: true });
  } catch (error) {
    return serverErrorResponse("Configuration could not be deleted.", error);
  }
}
