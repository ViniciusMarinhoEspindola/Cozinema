import { renderToStaticMarkup } from "react-dom/server";
import { beforeEach, expect, test, vi } from "vitest";
import type { components } from "@/lib/api/schema";
import { Ingredients } from "./ingredients";
import { formatTimer } from "./labels";
import { Allergens } from "./warnings";

let address = "";
vi.mock("next/navigation", () => ({
  useSearchParams: () => new URLSearchParams(address),
}));
beforeEach(() => {
  address = "";
});

type Allergens = components["schemas"]["RecipeAllergens"];

const ingredient = {
  name: "batata",
  quantity: 400,
  unit: "Gram",
  note: null,
  substitute: null,
};
const withSubstitute = {
  ...ingredient,
  unit: "Gram",
  substitute: "mandioca",
} as const;
const plain = { ...ingredient, unit: "Gram" } as const;

function renderAllergens(
  allergens: Partial<Allergens>,
  ingredients = [plain] as const,
) {
  return renderToStaticMarkup(
    <Allergens
      recipe={{
        allergens: {
          reviewStatus: "Complete",
          contains: [],
          substitutesCovered: false,
          ...allergens,
        },
        ingredients: [...ingredients],
      }}
    />,
  );
}

test("an incomplete list says so, with and without known allergens", () => {
  const known = renderAllergens({
    reviewStatus: "Incomplete",
    contains: ["Cereals", "Milk"],
  });
  expect(known).toContain("trigo, centeio, cevada ou aveia");
  expect(known).toContain("leite");
  expect(known).toContain("lista está incompleta");

  const unknown = renderAllergens({ reviewStatus: "Incomplete" });
  expect(unknown).toContain("lista está incompleta");
  expect(unknown).not.toContain("Nenhum alérgeno");
});

test("a complete list shows the allergens or that none was found", () => {
  const some = renderAllergens({ contains: ["Eggs"] });
  expect(some).toContain("ovos");
  expect(some).not.toContain("incompleta");
  expect(some).not.toContain("Nenhum alérgeno");

  expect(renderAllergens({})).toContain("Nenhum alérgeno");
});

test("labels always need a check, and substitutes are mentioned when there is one", () => {
  expect(renderAllergens({})).toContain("Confira sempre os rótulos");
  expect(renderAllergens({})).not.toContain("substitutos");

  const html = renderToStaticMarkup(
    <Allergens
      recipe={{
        allergens: {
          reviewStatus: "Complete",
          contains: [],
          substitutesCovered: false,
        },
        ingredients: [withSubstitute],
      }}
    />,
  );
  expect(html).toContain("substitutos sugeridos não foram considerados");
});

test("the servings of the address change only the quantities, with a warning", () => {
  const render = () =>
    renderToStaticMarkup(
      <Ingredients ingredients={[withSubstitute]} originalServings={2} />,
    );

  expect(render()).toContain("400 g");
  expect(render()).toContain("Não achou? Use mandioca.");
  expect(render()).not.toContain("receita original");

  address = "porcoes=3";
  expect(render()).toContain("600 g");
  expect(render()).toContain("3 porções");
  expect(render()).toContain("original, para 2 porções");
});

test.each([
  [480, "8 min"],
  [30, "30 s"],
  [90, "1 min 30 s"],
])("timer of %i s is %s", (seconds, text) => {
  expect(formatTimer(seconds)).toBe(text);
});
