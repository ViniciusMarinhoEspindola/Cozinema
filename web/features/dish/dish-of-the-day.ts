const DAY_MS = 86_400_000;

const saoPauloDate = new Intl.DateTimeFormat("en-CA", {
  timeZone: "America/Sao_Paulo",
});

/** The same dish for everybody, from midnight to midnight in São Paulo. */
export function pickDishOfTheDay<T>(
  dishes: readonly T[],
  now: Date,
): T | undefined {
  // The format of en-CA is year-month-day, which Date.parse reads as UTC.
  const day = Date.parse(saoPauloDate.format(now)) / DAY_MS;
  return dishes[day % dishes.length];
}
