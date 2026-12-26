import type { components } from "@/lib/api/schema";
import { formatQuantity } from "./quantity";
import { formatServings } from "./servings";

type Recipe = components["schemas"]["RecipeDetails"];
type Ingredient = Recipe["ingredients"][number];

function describeIngredient({
  quantity,
  unit,
  name,
  note,
}: Ingredient): string {
  const amount = formatQuantity(quantity, unit);
  const text =
    quantity === null
      ? `${name} ${amount}`
      : `${amount} ${unit === null ? "" : "de "}${name}`;
  return note ? `${text}, ${note}` : text;
}

/**
 * The recipe for search engines, with its original servings. It only has what the page shows:
 * no author, rating or photo is made up.
 */
export function RecipeStructuredData({
  recipe,
  url,
  image,
}: {
  recipe: Recipe;
  url: string;
  image: string;
}) {
  const data = {
    "@context": "https://schema.org",
    "@type": "Recipe",
    name: `${recipe.dish.name}: ${recipe.name}`,
    ...(recipe.description && { description: recipe.description }),
    url,
    image: [image],
    recipeYield: formatServings(recipe.servings),
    totalTime: `PT${recipe.minutes}M`,
    recipeIngredient: recipe.ingredients.map(describeIngredient),
    recipeInstructions: recipe.steps.map((step) => ({
      "@type": "HowToStep",
      text: step.text,
    })),
  };
  // Without "<", no text can close the script. JSON reads \u003c as the same character.
  return (
    <script type="application/ld+json">
      {JSON.stringify(data).replaceAll("<", "\\u003c")}
    </script>
  );
}
