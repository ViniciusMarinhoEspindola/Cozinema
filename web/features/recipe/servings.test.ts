import { expect, test } from "vitest";
import { formatServings, maxServings, parseServings } from "./servings";

test.each([
  ["1", 1],
  ["12", 12],
  ["13", 4],
  ["0", 4],
  ["-1", 4],
  ["2.5", 4],
  ["1e1", 4],
  ["abc", 4],
  ["", 4],
  [null, 4],
])("%j servings of a recipe for 4 becomes %i", (value, servings) => {
  expect(parseServings(value, 4)).toBe(servings);
});

test("a recipe for more than 12 has its own number as the limit", () => {
  expect(maxServings(4)).toBe(12);
  expect(maxServings(30)).toBe(30);
  expect(parseServings("30", 30)).toBe(30);
  expect(parseServings("31", 30)).toBe(30);
});

test("one serving is singular", () => {
  expect(formatServings(1)).toBe("1 porção");
  expect(formatServings(2)).toBe("2 porções");
});
