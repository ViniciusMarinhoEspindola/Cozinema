import { readFileSync } from "node:fs";
import { renderToStaticMarkup } from "react-dom/server";
import { expect, test } from "vitest";
import { DishIllustration } from "./dish-illustration";
import { getIllustration } from "./illustrations";

// Read instead of imported: the image of the site is built without the rest of the repository.
const seed = JSON.parse(
  readFileSync(
    new URL(
      "../../../src/Cozinema.Infrastructure/Seeding/development.json",
      import.meta.url,
    ),
    "utf8",
  ),
) as { dishes: { illustration: string }[] };

const generic = getIllustration("unknown");

test.each(seed.dishes.map((dish) => dish.illustration))(
  "%s has its own drawing",
  (key) => {
    expect(getIllustration(key).image).not.toBe(generic.image);
  },
);

test.each(["unknown", "", "constructor", "__proto__"])(
  "key %j gets the generic drawing",
  (key) => {
    expect(getIllustration(key)).toBe(generic);
    expect(generic.image).toBeTruthy();
  },
);

test("the drawing is hidden from screen readers", () => {
  expect(
    renderToStaticMarkup(<DishIllustration illustration="onigiri" />),
  ).toContain('alt=""');
});
