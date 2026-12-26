"use client";

import { useSearchParams } from "next/navigation";
import { useCallback, useSyncExternalStore } from "react";
import { ButtonLink } from "@/components/ui/button";
import { SERVINGS_PARAM } from "@/features/recipe";
import { readSession } from "./storage";

function subscribe(onChange: () => void) {
  window.addEventListener("storage", onChange);
  return () => window.removeEventListener("storage", onChange);
}

/** Opens cook mode, in the step where the person stopped if there is progress to go on with. */
export function CookLink({
  recipeId,
  signature,
}: {
  recipeId: string;
  signature: string;
}) {
  const getStep = useCallback(() => {
    const session = readSession(recipeId, signature, Date.now());
    return session === null || session === "changed" ? null : session.step;
  }, [recipeId, signature]);
  const step = useSyncExternalStore(subscribe, getStep, () => null);

  const servings = useSearchParams().get(SERVINGS_PARAM);
  const query = servings
    ? `?${new URLSearchParams({ [SERVINGS_PARAM]: servings })}`
    : "";
  return (
    <ButtonLink
      href={`/receitas/${recipeId}/cozinhar${query}`}
      className="w-full"
    >
      {step === null ? "Começar a cozinhar" : `Continuar do passo ${step + 1}`}
    </ButtonLink>
  );
}
