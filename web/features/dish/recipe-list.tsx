import Link from "next/link";
import type { components } from "@/lib/api/schema";

type RecipeSummary = components["schemas"]["RecipeSummary"];

const difficulties: Record<RecipeSummary["difficulty"], string> = {
  Easy: "Fácil",
  Medium: "Médio",
  Hard: "Difícil",
};

export function RecipeList({ recipes }: { recipes: RecipeSummary[] }) {
  return (
    <ul className="flex flex-col gap-3">
      {recipes.map((recipe) => (
        <li key={recipe.id}>
          <Link
            href={`/receitas/${recipe.id}`}
            className="flex flex-col gap-1 rounded-control border-2 border-control p-4"
          >
            <span className="text-lg font-bold">{recipe.name}</span>
            {recipe.description && <span>{recipe.description}</span>}
            <span className="text-muted">
              {recipe.minutes} min · {difficulties[recipe.difficulty]} ·{" "}
              {recipe.stepCount} {recipe.stepCount === 1 ? "passo" : "passos"}
            </span>
            {recipe.containsAlcohol && (
              <span className="font-bold text-accent">Contém álcool</span>
            )}
          </Link>
        </li>
      ))}
    </ul>
  );
}
