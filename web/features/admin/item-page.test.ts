import { expect, test } from "vitest";
import { latestVersion } from "./item-page";

test("follows only the changes of this person, and only of this item", () => {
  // 1 → 2 → 3 by this person. Then someone else saved 8, and this person changed it to 9.
  const moves = { "/a": { 1: 2, 2: 3, 8: 9 }, "/b": { 3: 4 } };

  expect(latestVersion(moves, "/a", 1)).toBe(3);
  expect(latestVersion(moves, "/a", 3)).toBe(3);
  expect(latestVersion(moves, "/a", 8)).toBe(9);
  expect(latestVersion(moves, "/c", 1)).toBe(1);
});
