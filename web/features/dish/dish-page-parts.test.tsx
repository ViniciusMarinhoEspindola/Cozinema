import { renderToStaticMarkup } from "react-dom/server";
import { expect, test } from "vitest";
import { DishCard, DishHighlight } from "./dish-card";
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

test("only the dish in evidence loads its image first", () => {
  const dish = {
    slug: "onigiri",
    name: "Onigiri",
    category: "Food",
    illustration: "onigiri",
  } as const;

  const highlight = renderToStaticMarkup(
    <DishHighlight dish={dish} label="Prato do dia" />,
  );
  expect(highlight).toContain('loading="eager"');
  expect(highlight).toMatch(/<img[^>]*fetchPriority="high"/i);

  const card = renderToStaticMarkup(<DishCard dish={dish} />);
  expect(card).toContain('loading="lazy"');
  expect(card).not.toMatch(/fetchPriority/i);
});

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
