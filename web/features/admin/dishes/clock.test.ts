import { expect, test } from "vitest";
import { formatClock, parseClock } from "./clock";

test.each([
  ["0:00", 0],
  ["3:30", 210],
  ["62:30", 3750],
  ["1:02:30", 3750],
  ["120:00", 7200],
])("%s is a time", (text, seconds) => {
  expect(parseClock(text)).toBe(seconds);
});

test.each(["", "62", "3:60", "1:60:00", "-1:00", "1:2:3", "3:5", "a:30"])(
  "'%s' is not a time",
  (text) => {
    expect(parseClock(text)).toBeNull();
  },
);

test.each([
  [0, "0:00"],
  [210, "3:30"],
  [3750, "1:02:30"],
  [36_005, "10:00:05"],
])("%i seconds are shown as %s, which is read back", (seconds, text) => {
  expect(formatClock(seconds)).toBe(text);
  expect(parseClock(text)).toBe(seconds);
});
