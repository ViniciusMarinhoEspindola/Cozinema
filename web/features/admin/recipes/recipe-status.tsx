"use client";

import { useRouter } from "next/navigation";
import { useEffect, useLayoutEffect, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { write } from "@/lib/api/browser";
import type { components } from "@/lib/api/schema";
import { useRefusal } from "../item-page";
import { describeRefusal, FAILED } from "../refusals";
import { useExits } from "../use-exits";
import { describeStatus } from "./describe";

/** What is on the site and what is not. Editing a published recipe starts here, with a draft. */
export function RecipeStatus({
  recipe,
}: {
  recipe: Pick<components["schemas"]["AdminRecipe"], "id" | "status" | "draft">;
}) {
  const router = useRouter();
  const exits = useExits();
  const { refusal, keepRefusal } = useRefusal();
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

  // Without a draft, what can be refused is archiving, and with one, discarding it.
  const current = `/admin/recipes/${recipe.id}${recipe.draft ? "/draft" : ""}`;
  const gone = refusal && refusal.item !== current ? refusal.text : "";

  async function open() {
    const exitsBefore = exits.current;
    setBusy(true);
    setError("");
    keepRefusal(undefined);
    const result = await write("POST", `/admin/recipes/${recipe.id}/draft`);
    setBusy(false);
    if (exits.current !== exitsBefore) {
      // Where the person is now may show this recipe.
      router.refresh();
      return;
    }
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
        {error || gone}
      </p>
    </div>
  );
}
