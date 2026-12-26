import { renderToStaticMarkup } from "react-dom/server";
import { expect, test } from "vitest";
import { RecipeList } from "./recipe-list";
import { Scenes } from "./scenes";

const appearance = {
  title: {
    slug: "aurora",
    name: "Aurora",
    type: "Movie",
    isAnime: false,
    year: null,
  },
  season: null,
  episode: null,
  scene: "O final da história.",
  mediaVersion: null,
} as const;

test("the scene starts closed, with a spoiler warning", () => {
  const html = renderToStaticMarkup(<Scenes appearances={[appearance]} />);

  expect(html).toMatch(
    /<details(?![^>]*\bopen\b)[^>]*><summary[^>]*>Mostrar a cena \(contém spoiler\)/,
  );
});

test("without a scene there is nothing to open", () => {
  const html = renderToStaticMarkup(
    <Scenes appearances={[{ ...appearance, scene: null }]} />,
  );

  expect(html).toContain("Aurora");
  expect(html).not.toContain("<details");
});

test("only a recipe with alcohol says so", () => {
  const recipe = {
    id: "0",
    name: "Receita",
    description: null,
    servings: 1,
    minutes: 5,
    difficulty: "Easy",
    stepCount: 1,
    containsAlcohol: false,
  } as const;
  const render = (containsAlcohol: boolean) =>
    renderToStaticMarkup(
      <RecipeList recipes={[{ ...recipe, containsAlcohol }]} />,
    );

  expect(render(true)).toContain("Contém álcool");
  expect(render(false)).not.toContain("Contém álcool");
  expect(render(false)).toContain("1 passo<");
});
