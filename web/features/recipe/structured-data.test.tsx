import { renderToStaticMarkup } from "react-dom/server";
import { expect, test } from "vitest";
import type { components } from "@/lib/api/schema";
import { RecipeStructuredData } from "./structured-data";

const recipe: components["schemas"]["RecipeDetails"] = {
  id: "0",
  name: "Da casa",
  description: null,
  dish: {
    slug: "prato",
    name: "Prato",
    category: "Food",
    illustration: "prato",
  },
  servings: 2,
  minutes: 90,
  difficulty: "Easy",
  containsAlcohol: false,
  allergens: {
    reviewStatus: "Incomplete",
    contains: [],
    substitutesCovered: false,
  },
  ingredients: [
    {
      name: "arroz",
      quantity: 1.5,
      unit: "Cup",
      note: "lavado",
      substitute: null,
    },
    { name: "ovo", quantity: 2, unit: null, note: null, substitute: null },
    { name: "sal", quantity: null, unit: null, note: null, substitute: null },
  ],
  steps: [{ text: "Misture.", timerSeconds: 60 }],
};

function render(changes: Partial<typeof recipe> = {}) {
  const html = renderToStaticMarkup(
    <RecipeStructuredData
      recipe={{ ...recipe, ...changes }}
      url="https://x/r"
      image="https://x/i"
    />,
  );
  const content = html.slice(
    html.indexOf(">") + 1,
    html.lastIndexOf("</script>"),
  );
  return { content, data: JSON.parse(content) as Record<string, unknown> };
}

test("describes the recipe as the page shows it", () => {
  expect(render().data).toEqual({
    "@context": "https://schema.org",
    "@type": "Recipe",
    name: "Prato: Da casa",
    url: "https://x/r",
    image: ["https://x/i"],
    recipeYield: "2 porções",
    totalTime: "PT90M",
    recipeIngredient: ["1½ xícara de arroz, lavado", "2 ovo", "sal a gosto"],
    recipeInstructions: [{ "@type": "HowToStep", text: "Misture." }],
  });
});

test("text of the recipe cannot leave the script", () => {
  const text = `</script><script>alert("1")</script><!-- & 'fim'`;
  const { content, data } = render({ description: text });

  expect(content).not.toContain("<");
  expect(data.description).toBe(text);
});
