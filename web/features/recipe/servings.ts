export const SERVINGS_PARAM = "porcoes";

/** A recipe made for more than 12 people keeps its own number as the limit. */
export function maxServings(original: number): number {
  return Math.max(12, original);
}

/** Servings in the address. An invalid value is ignored, and the ones of the recipe are used. */
export function parseServings(value: string | null, original: number): number {
  const servings =
    value !== null && /^\d{1,4}$/.test(value) ? Number(value) : original;
  return servings >= 1 && servings <= maxServings(original)
    ? servings
    : original;
}

export function formatServings(servings: number): string {
  return `${servings} ${servings === 1 ? "porção" : "porções"}`;
}
