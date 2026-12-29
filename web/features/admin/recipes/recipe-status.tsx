"use client";

import { useRouter } from "next/navigation";
import { useEffect, useLayoutEffect, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { write } from "@/lib/api/browser";
import type { components } from "@/lib/api/schema";
import { describeRefusal, FAILED } from "../refusals";
import { describeStatus } from "./describe";

/** What is on the site and what is not. Editing a published recipe starts here, with a draft. */
export function RecipeStatus({
  recipe,
}: {
  recipe: Pick<components["schemas"]["AdminRecipe"], "id" | "status" | "draft">;
}) {
  const router = useRouter();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const text = useRef<HTMLParagraphElement>(null);

  // The button that changed it is gone, and the focus with it.
  const state = `${recipe.status}:${recipe.draft !== null}`;
  const before = useRef(state);
  useEffect(() => {
    if (before.current === state) return;
    before.current = state;
    text.current?.focus();
  }, [state]);

  // Next.js keeps the page when the person leaves, and an old error would be there on the way back.
  useLayoutEffect(() => () => setError(""), []);

  async function open() {
    setBusy(true);
    setError("");
    const result = await write("POST", `/admin/recipes/${recipe.id}/draft`);
    setBusy(false);
    if (result.status === "signed-out")
      setError("Sua sessão terminou. Entre de novo.");
    else if (result.status === "failed") setError(FAILED);
    else if (result.status === "refused")
      setError(describeRefusal(result.code));
    // Also when it was refused: the page is behind.
    if (result.status === "ok" || result.status === "refused") router.refresh();
  }

  return (
    <div className="mb-6 flex flex-col items-start gap-3">
      <p ref={text} tabIndex={-1}>
        {describeStatus(recipe)}
      </p>
      {recipe.status === "Published" && !recipe.draft && (
        <Button disabled={busy} onClick={open}>
          Editar
        </Button>
      )}
      <p role="alert" className="font-bold text-accent empty:hidden">
        {error}
      </p>
    </div>
  );
}
