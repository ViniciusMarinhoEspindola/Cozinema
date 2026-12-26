"use client";

import { useSearchParams } from "next/navigation";
import { Notice } from "@/components/ui/notice";
import type { components } from "@/lib/api/schema";
import { formatQuantity } from "./quantity";
import {
  formatServings,
  maxServings,
  parseServings,
  SERVINGS_PARAM,
} from "./servings";

type Ingredient = components["schemas"]["RecipeIngredientDetails"];

/** The address holds the servings, so they survive a reload and can be shared. */
export function Ingredients({
  ingredients,
  originalServings,
}: {
  ingredients: Ingredient[];
  originalServings: number;
}) {
  const params = useSearchParams();
  const servings = parseServings(params.get(SERVINGS_PARAM), originalServings);

  function change(next: number) {
    if (next < 1 || next > maxServings(originalServings)) return;
    const address = new URL(window.location.href);
    if (next === originalServings) address.searchParams.delete(SERVINGS_PARAM);
    else address.searchParams.set(SERVINGS_PARAM, String(next));
    window.history.replaceState(null, "", address);
  }

  return (
    <section>
      <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
        <h2 className="text-2xl">Ingredientes</h2>
        <div className="flex items-center gap-2">
          <StepButton
            label="Menos porções"
            disabled={servings === 1}
            onClick={() => change(servings - 1)}
          >
            −
          </StepButton>
          <output aria-live="polite" className="min-w-24 text-center font-bold">
            {formatServings(servings)}
          </output>
          <StepButton
            label="Mais porções"
            disabled={servings === maxServings(originalServings)}
            onClick={() => change(servings + 1)}
          >
            +
          </StepButton>
        </div>
      </div>
      {servings !== originalServings && (
        <Notice>
          Só as quantidades desta lista mudam. Os passos, os tempos e os timers
          são os da receita original, para {formatServings(originalServings)}.
        </Notice>
      )}
      <ul>
        {ingredients.map((ingredient, index) => (
          <li
            key={index}
            className="grid grid-cols-[7rem_minmax(0,1fr)] gap-3 border-b border-line py-3"
          >
            <span className="font-bold text-accent">
              {formatQuantity(
                ingredient.quantity,
                ingredient.unit,
                servings / originalServings,
              )}
            </span>
            <span>
              {ingredient.name}
              {ingredient.note && `, ${ingredient.note}`}
              {ingredient.substitute && (
                <span className="block text-sm text-muted">
                  Não achou? Use {ingredient.substitute}.
                </span>
              )}
            </span>
          </li>
        ))}
      </ul>
    </section>
  );
}

/** "aria-disabled" instead of "disabled", which would drop the focus at the limit. */
function StepButton({
  label,
  disabled,
  onClick,
  children,
}: {
  label: string;
  disabled: boolean;
  onClick: () => void;
  children: string;
}) {
  return (
    <button
      type="button"
      aria-label={label}
      aria-disabled={disabled}
      onClick={onClick}
      className="size-12 cursor-pointer rounded-control border-2 border-control text-2xl font-bold aria-disabled:cursor-default aria-disabled:opacity-40"
    >
      {children}
    </button>
  );
}
