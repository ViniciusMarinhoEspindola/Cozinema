import { expect, test } from "vitest";
import { optionalNumber, optionalText, slugFor, textOf } from "./form-data";

test("an empty field is not informed", () => {
  const data = new FormData();
  data.set("name", "  Aurora ");
  data.set("blank", "  ");
  data.set("zero", "0");

  expect(textOf(data, "name")).toBe("Aurora");
  expect(optionalText(data, "blank")).toBeNull();
  expect(optionalText(data, "missing")).toBeNull();
  expect(optionalNumber(data, "blank")).toBeNull();
  expect(optionalNumber(data, "zero")).toBe(0);
});

test.each([
  ["Ação à mesa!", "acao-a-mesa"],
  ["  Food Wars! 2 ", "food-wars-2"],
  ["千と千尋", ""],
  ["a".repeat(99) + " b", "a".repeat(99)],
])("address suggested for %s", (name, slug) => {
  expect(slugFor(name)).toBe(slug);
});
