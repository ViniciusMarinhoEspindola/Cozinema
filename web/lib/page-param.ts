export type SearchParams = Record<string, string | string[] | undefined>;

/** First value of a parameter, which may be repeated in the address. */
export function firstValue(value: string | string[] | undefined): string {
  return (Array.isArray(value) ? value[0] : value) ?? "";
}

// Limit of the API.
const LAST_PAGE = 10_000;

/** An invalid page is ignored and becomes the first one. */
export function parsePage(value: string | string[] | undefined): number {
  const text = firstValue(value);
  const page = /^\d{1,5}$/.test(text) ? Number(text) : 1;
  return page >= 1 && page <= LAST_PAGE ? page : 1;
}
