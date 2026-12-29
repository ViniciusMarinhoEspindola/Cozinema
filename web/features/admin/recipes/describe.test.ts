import { expect, test } from "vitest";
import { describeRecipe, describeStatus, missingToPublish } from "./describe";

const content = {
  name: "Do zero",
  description: null,
  servings: 1,
  minutes: 1,
  difficulty: "Easy",
  containsAlcohol: false,
  allergens: {
    reviewStatus: "Complete",
    contains: [],
    substitutesCovered: false,
  },
  ingredients: [],
  steps: [],
} as const;

test("the list tells a new draft from changes to what is on the site", () => {
  const recipe = { dishName: "Sopa", draftEditedAt: "2026-03-02T01:00:00Z" };

  expect(describeRecipe({ ...recipe, status: "Draft" })).toBe(
    "Sopa · Nunca publicada",
  );
  expect(describeRecipe({ ...recipe, status: "Published" })).toBe(
    "Sopa · Publicada, com mudanças não publicadas",
  );
  expect(
    describeRecipe({ ...recipe, status: "Published", draftEditedAt: null }),
  ).toBe("Sopa · Publicada");
});

test("the page says that the site did not change yet, and when the draft did", () => {
  // 01:00 of the 2nd in UTC is still the 1st in São Paulo.
  const draft = {
    version: 1,
    editedAt: "2026-03-02T01:00:00Z",
    content: { ...content, ingredients: [], steps: [] },
  };
  const text = describeStatus({
    status: "Published",
    draft: {
      ...draft,
      content: {
        ...draft.content,
        allergens: { ...content.allergens, contains: [] },
      },
    },
  });
  expect(text).toContain("O site continua com a versão anterior.");
  expect(text).toContain("01/03/2026 às 22:00");
  expect(describeStatus({ status: "Archived", draft: null })).toBe(
    "Arquivada.",
  );
});

test("says what is missing to publish", () => {
  const step = { text: "Misture.", timerSeconds: null };
  expect(missingToPublish({ ingredients: [], steps: [] })).toBe(
    "um ingrediente e um passo",
  );
  expect(missingToPublish({ ingredients: [], steps: [step] })).toBe(
    "um ingrediente",
  );
});
