import type { ReactNode } from "react";
import type { components } from "@/lib/api/schema";
import { Ingredients } from "./ingredients";
import { difficultyLabels, formatTimer } from "./labels";
import { AlcoholWarning, Allergens } from "./warnings";

type Recipe = Pick<
  components["schemas"]["RecipeDetails"],
  | "allergens"
  | "containsAlcohol"
  | "difficulty"
  | "ingredients"
  | "minutes"
  | "servings"
  | "steps"
>;

/** What the public reads of a recipe. The preview of the administration shows the same. */
export function RecipeBody({
  recipe,
  scenes,
}: {
  recipe: Recipe;
  scenes?: ReactNode;
}) {
  return (
    <>
      <dl className="flex flex-wrap gap-x-8 gap-y-2">
        <Fact name="Preparo" value={`${recipe.minutes} min`} />
        <Fact name="Dificuldade" value={difficultyLabels[recipe.difficulty]} />
        <Fact name="Passos" value={String(recipe.steps.length)} />
      </dl>
      {recipe.containsAlcohol && <AlcoholWarning />}
      {scenes}
      <Ingredients
        ingredients={recipe.ingredients}
        originalServings={recipe.servings}
      />
      <Allergens recipe={recipe} />
      <section>
        <h2 className="mb-2 text-2xl">Preparo</h2>
        <ol className="list-decimal pl-6 marker:font-bold">
          {recipe.steps.map((step, index) => (
            <li key={index} className="py-2 pl-1">
              {step.text}
              {step.timerSeconds !== null && (
                <span className="block text-sm text-muted">
                  Timer: {formatTimer(step.timerSeconds)}
                </span>
              )}
            </li>
          ))}
        </ol>
      </section>
    </>
  );
}

function Fact({ name, value }: { name: string; value: string }) {
  return (
    <div className="flex flex-col-reverse">
      <dt className="text-sm text-muted">{name}</dt>
      <dd className="text-lg font-bold">{value}</dd>
    </div>
  );
}
