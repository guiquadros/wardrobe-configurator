import { NextResponse } from "next/server";
import { isWardrobeInput } from "@/lib/wardrobe";
import {
  createConfiguration,
  deleteConfiguration,
  listConfigurations,
} from "@/lib/storage";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

export async function GET() {
  try {
    const configurations = await listConfigurations();
    return NextResponse.json({ configurations });
  } catch (error) {
    console.error("Could not list wardrobe configurations:", error);
    return NextResponse.json(
      { error: "Saved configurations could not be read." },
      { status: 500 },
    );
  }
}

export async function POST(request: Request) {
  let body: unknown;
  try {
    body = await request.json();
  } catch {
    return NextResponse.json({ error: "Request body must be valid JSON." }, { status: 400 });
  }

  if (!isWardrobeInput(body)) {
    return NextResponse.json(
      { error: "Configuration is invalid. Check its name, dimensions, and selected options." },
      { status: 400 },
    );
  }

  try {
    const configuration = await createConfiguration(body);
    return NextResponse.json({ configuration }, { status: 201 });
  } catch (error) {
    console.error("Could not save wardrobe configuration:", error);
    return NextResponse.json(
      { error: "Configuration could not be saved." },
      { status: 500 },
    );
  }
}

export async function DELETE(request: Request) {
  const id = new URL(request.url).searchParams.get("id");
  if (!id) {
    return NextResponse.json({ error: "An id query parameter is required." }, { status: 400 });
  }

  try {
    const deleted = await deleteConfiguration(id);
    if (!deleted) {
      return NextResponse.json({ error: "Configuration was not found." }, { status: 404 });
    }
    return NextResponse.json({ deleted: true });
  } catch (error) {
    console.error("Could not delete wardrobe configuration:", error);
    return NextResponse.json(
      { error: "Configuration could not be deleted." },
      { status: 500 },
    );
  }
}
