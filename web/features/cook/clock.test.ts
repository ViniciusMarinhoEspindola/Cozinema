import { expect, test } from "vitest";
import { formatAgo, formatClock } from "./clock";

test.each([
  [480_000, "08:00"],
  [479_001, "08:00"],
  [479_000, "07:59"],
  [1, "00:01"],
  [0, "00:00"],
  [3_600_000, "60:00"],
])("%i ms is %s", (ms, text) => {
  expect(formatClock(ms)).toBe(text);
});

test.each([
  [59_999, ""],
  [60_000, "há 1 min"],
  [3_599_999, "há 59 min"],
  [7_200_000, "há 2 h"],
])("%i ms ago is %j", (ms, text) => {
  expect(formatAgo(ms)).toBe(text);
});
