import type { components } from "@/lib/api/schema";
import { parseClock } from "../clock";
import { optionalText, textOf } from "../form-data";

type Schemas = components["schemas"];

/**
 * "1,5" as a number. Null when the API would refuse it, and for "1.500", which is 1500 for who
 * writes it in Portuguese and would be saved as 1.5.
 */
export function parseQuantity(text: string): number | null {
  if (!/^\d{1,6}(,\d{1,3}|\.\d{1,2})?$/.test(text)) return null;
  return Number(text.replace(",", ".")) || null;
}

export function formatQuantityInput(quantity: number | null): string {
  return quantity === null ? "" : String(quantity).replace(".", ",");
}

/** How the API names a field of a line, which is also the name of the control. */
export function lineField(list: string, index: number, field: string) {
  return `${list}[${index}].${field}`;
}

/** The form in the shape of the API, or the fields that are wrong. The rest is checked by the browser. */
export function readRecipe(
  data: FormData,
): { body: Schemas["RecipeInput"] } | { invalid: string[] } {
  const invalid: string[] = [];

  const ingredients: Schemas["RecipeIngredientInput"][] = [];
  for (let index = 0; ; index++) {
    const name = (field: string) => lineField("ingredients", index, field);
    if (!data.has(name("quantity"))) break;
    const ingredientId = textOf(data, name("ingredientId"));
    if (!ingredientId) invalid.push(name("ingredientId"));
    const text = textOf(data, name("quantity"));
    const quantity = text ? parseQuantity(text) : null;
    if (text && quantity === null) invalid.push(name("quantity"));
    const unit = optionalText(data, name("unit")) as Schemas["Unit"] | null;
    if (unit && !text) invalid.push(name("unit"));
    ingredients.push({
      ingredientId,
      quantity,
      unit,
      note: optionalText(data, name("note")),
      substitute: optionalText(data, name("substitute")),
    });
  }

  const steps: Schemas["RecipeStepInput"][] = [];
  for (let index = 0; ; index++) {
    const name = (field: string) => lineField("steps", index, field);
    if (!data.has(name("text"))) break;
    const text = textOf(data, name("text"));
    if (!text) invalid.push(name("text"));
    const time = textOf(data, name("timerSeconds"));
    const timerSeconds = time ? parseClock(time) || null : null;
    if (time && timerSeconds === null) invalid.push(name("timerSeconds"));
    steps.push({ text, timerSeconds });
  }

  if (invalid.length > 0) return { invalid };
  return {
    body: {
      name: textOf(data, "name"),
      description: optionalText(data, "description"),
      servings: Number(textOf(data, "servings")),
      minutes: Number(textOf(data, "minutes")),
      difficulty: textOf(data, "difficulty") as Schemas["Difficulty"],
      containsAlcohol: textOf(data, "containsAlcohol") === "yes",
      ingredients,
      steps,
    },
  };
}
