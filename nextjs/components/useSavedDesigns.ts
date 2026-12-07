"use client";

import { useCallback, useEffect, useState } from "react";
import { configurationsClient } from "@/lib/configurationsClient";
import type { WardrobeConfig, WardrobeInput } from "@/lib/wardrobe";

export type StatusMessage = { text: string; kind: "success" | "error" };

function errorText(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback;
}

/**
 * Owns the list of saved designs and the save/update/delete requests against the API.
 * The editable configuration itself stays in `Configurator`; this hook only handles persistence.
 */
export function useSavedDesigns() {
  const [designs, setDesigns] = useState<WardrobeConfig[]>([]);
  const [busy, setBusy] = useState(false);
  const [status, setStatus] = useState<StatusMessage | null>(null);

  const refresh = useCallback(
    (signal?: AbortSignal) => configurationsClient.list(signal).then(setDesigns, (error: unknown) => {
      if (signal?.aborted) return;
      setStatus({ text: errorText(error, "Could not load saved designs."), kind: "error" });
    }),
    [],
  );

  useEffect(() => {
    const controller = new AbortController();
    void refresh(controller.signal);
    // Designs can also be saved from the Unity demo, so refresh whenever this tab regains focus.
    const refreshOnFocus = () => void refresh();
    window.addEventListener("focus", refreshOnFocus);
    return () => {
      controller.abort();
      window.removeEventListener("focus", refreshOnFocus);
    };
  }, [refresh]);

  /** Runs one API mutation with shared busy/status handling. Resolves to `null` when it fails. */
  async function mutate<T>(operation: () => Promise<T>, successText: string, fallbackError: string): Promise<T | null> {
    setBusy(true);
    setStatus(null);
    try {
      const result = await operation();
      setStatus({ text: successText, kind: "success" });
      return result;
    } catch (error) {
      setStatus({ text: errorText(error, fallbackError), kind: "error" });
      return null;
    } finally {
      setBusy(false);
    }
  }

  const create = (input: WardrobeInput) => mutate(async () => {
    const created = await configurationsClient.create(input);
    setDesigns((current) => [created, ...current]);
    return created;
  }, "Design saved to your studio.", "Could not save this design.");

  const update = (id: string, input: WardrobeInput) => mutate(async () => {
    const updated = await configurationsClient.update(id, input);
    // The list is ordered by `updatedAt`, so the updated design moves to the top.
    setDesigns((current) => [updated, ...current.filter((design) => design.id !== id)]);
    return updated;
  }, "Saved design updated.", "Could not update this design.");

  const remove = (id: string) => mutate(async () => {
    await configurationsClient.remove(id);
    setDesigns((current) => current.filter((design) => design.id !== id));
    return true;
  }, "Saved design removed.", "Could not delete this design.");

  return { designs, busy, status, setStatus, refresh, create, update, remove };
}
