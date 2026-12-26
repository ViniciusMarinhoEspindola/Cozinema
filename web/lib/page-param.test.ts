import { expect, test } from "vitest";
import { parsePage } from "./page-param";

test.each([
  ["1", 1],
  ["7", 7],
  ["10000", 10_000],
  [["3", "5"], 3],
  [undefined, 1],
  ["", 1],
  ["0", 1],
  ["-2", 1],
  ["1.5", 1],
  ["1e3", 1],
  ["10001", 1],
  ["abc", 1],
])("page %j becomes %i", (value, page) => {
  expect(parsePage(value)).toBe(page);
});
