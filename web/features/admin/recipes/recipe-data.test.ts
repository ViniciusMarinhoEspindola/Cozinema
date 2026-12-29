import { expect, test } from "vitest";
import { formatQuantityInput, parseQuantity, readRecipe } from "./recipe-data";

test.each([
  ["1,5", 1.5],
  ["0,333", 0.333],
  ["1.5", 1.5],
  ["999999,999", 999999.999],
  ["0", null],
  ["1,2345", null],
  ["-1", null],
  ["1/2", null],
  ["1.000,5", null],
  ["1.500", null],
  ["0.333", null],
])("the quantity %s is %s", (text, quantity) => {
  expect(parseQuantity(text)).toBe(quantity);
});

test("a saved quantity is written as it is typed", () => {
  expect(formatQuantityInput(0.333)).toBe("0,333");
  expect(formatQuantityInput(200)).toBe("200");
  expect(formatQuantityInput(null)).toBe("");
});

function form(fields: Record<string, string>) {
  const data = new FormData();
  for (const [name, value] of Object.entries(fields)) data.set(name, value);
  return data;
}

test("reads the lines in the order of the form", () => {
  const result = readRecipe(
    form({
      name: " Sopa ",
      description: "",
      servings: "2",
      minutes: "30",
      difficulty: "Easy",
      containsAlcohol: "no",
      "ingredients[0].ingredientId": "b",
      "ingredients[0].quantity": "1,5",
      "ingredients[0].unit": "Cup",
      "ingredients[0].note": "picada",
      "ingredients[1].ingredientId": "a",
      "ingredients[1].quantity": "",
      "ingredients[1].unit": "",
      "steps[0].text": "Misture.",
      "steps[0].timerSeconds": "1:30",
      "steps[1].text": "Sirva.",
      "steps[1].timerSeconds": "",
    }),
  );

  expect(result).toEqual({
    body: {
      name: "Sopa",
      description: null,
      servings: 2,
      minutes: 30,
      difficulty: "Easy",
      containsAlcohol: false,
      ingredients: [
        {
          ingredientId: "b",
          quantity: 1.5,
          unit: "Cup",
          note: "picada",
          substitute: null,
        },
        {
          ingredientId: "a",
          quantity: null,
          unit: null,
          note: null,
          substitute: null,
        },
      ],
      steps: [
        { text: "Misture.", timerSeconds: 90 },
        { text: "Sirva.", timerSeconds: null },
      ],
    },
  });
});

test("says which line is wrong, with the name that the API uses", () => {
  expect(
    readRecipe(
      form({
        "ingredients[0].ingredientId": "a",
        "ingredients[0].quantity": "muito",
        "ingredients[1].quantity": "",
        "ingredients[1].unit": "Gram",
        "steps[0].text": " ",
        "steps[0].timerSeconds": "0:00",
      }),
    ),
  ).toEqual({
    invalid: [
      "ingredients[0].quantity",
      "ingredients[1].ingredientId",
      "ingredients[1].unit",
      "steps[0].text",
      "steps[0].timerSeconds",
    ],
  });
});
