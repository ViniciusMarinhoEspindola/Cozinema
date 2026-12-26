import { Notice } from "@/components/ui/notice";
import type { components } from "@/lib/api/schema";
import { allergenLabels } from "./labels";

type Recipe = components["schemas"]["RecipeDetails"];

export function AlcoholWarning() {
  return (
    <Notice>
      Contém álcool. Só para maiores de 18 anos, e nunca antes de dirigir.
    </Notice>
  );
}

/** Never says that a recipe is safe: only what is known and what is missing. */
export function Allergens({
  recipe,
}: {
  recipe: Pick<Recipe, "allergens" | "ingredients">;
}) {
  const { contains, reviewStatus, substitutesCovered } = recipe.allergens;
  const hasSubstitute = recipe.ingredients.some(
    (ingredient) => ingredient.substitute !== null,
  );

  return (
    <section className="rounded-card bg-surface p-5">
      <h2 className="mb-3 text-2xl">Alérgenos</h2>
      {contains.length > 0 && (
        <>
          <p className="font-bold">Contém:</p>
          <ul className="mb-3 list-disc pl-5">
            {contains.map((allergen) => (
              <li key={allergen}>{allergenLabels[allergen]}</li>
            ))}
          </ul>
        </>
      )}
      {reviewStatus === "Incomplete" && (
        <p className="mb-3 font-bold">
          Esta lista está incompleta. Há ingrediente que varia por marca ou que
          ainda não foi revisado.
        </p>
      )}
      {reviewStatus === "Complete" && contains.length === 0 && (
        <p className="mb-3">
          Nenhum alérgeno da lista da Anvisa foi identificado.
        </p>
      )}
      {hasSubstitute && !substitutesCovered && (
        <p className="mb-3">Os substitutos sugeridos não foram considerados.</p>
      )}
      <p>A lista pode falhar. Confira sempre os rótulos.</p>
    </section>
  );
}
