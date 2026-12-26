import { expect, test } from "vitest";
import { pickDishOfTheDay } from "./dish-of-the-day";

const dishes = ["a", "b", "c"];
const pick = (time: string) => pickDishOfTheDay(dishes, new Date(time));

test("is the same during the whole day in São Paulo", () => {
  expect(pick("2026-12-26T00:00:00-03:00")).toBe(
    pick("2026-12-26T23:59:59-03:00"),
  );
});

test("changes at midnight in São Paulo, not in UTC", () => {
  expect(pick("2026-12-26T23:59:59-03:00")).not.toBe(
    pick("2026-12-27T00:00:00-03:00"),
  );
  expect(pick("2026-12-26T20:59:59-03:00")).toBe(
    pick("2026-12-26T21:00:00-03:00"),
  );
});

test("goes through every dish", () => {
  const days = ["2026-12-26", "2026-12-27", "2026-12-28"].map((day) =>
    pick(`${day}T12:00:00Z`),
  );
  expect(new Set(days)).toEqual(new Set(dishes));
});

test("an empty catalog has no dish of the day", () => {
  expect(pickDishOfTheDay([], new Date())).toBeUndefined();
});
