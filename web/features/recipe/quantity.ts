import type { components } from "@/lib/api/schema";

type Unit = components["schemas"]["Unit"];

export const unitNames: Record<Unit, readonly [one: string, many: string]> = {
  Gram: ["g", "g"],
  Milliliter: ["ml", "ml"],
  Liter: ["litro", "litros"],
  Teaspoon: ["colher de chá", "colheres de chá"],
  Tablespoon: ["colher de sopa", "colheres de sopa"],
  Cup: ["xícara", "xícaras"],
  Glass: ["copo", "copos"],
  Shot: ["dose", "doses"],
  Drop: ["gota", "gotas"],
  Handful: ["punhado", "punhados"],
  Slice: ["fatia", "fatias"],
  Clove: ["dente", "dentes"],
  Stalk: ["talo", "talos"],
  Sprig: ["ramo", "ramos"],
  Leaf: ["folha", "folhas"],
  Sheet: ["folha", "folhas"],
  Package: ["pacote", "pacotes"],
  Can: ["lata", "latas"],
};

// The whole numbers around are here too, so 0.97 becomes 1.
const fractions = [
  [0, ""],
  [1 / 4, "¼"],
  [1 / 3, "⅓"],
  [1 / 2, "½"],
  [2 / 3, "⅔"],
  [3 / 4, "¾"],
  [1, ""],
] as const;

const FRACTION_TOLERANCE = 0.05;
const decimal = new Intl.NumberFormat("pt-BR", { maximumFractionDigits: 1 });

/** The number as shown, and its value, which decides the plural. */
function roundForKitchen(
  value: number,
  unit: Unit | null,
): [text: string, value: number] {
  if (unit === "Gram" || unit === "Milliliter") {
    const whole = Math.max(1, Math.round(value));
    return [String(whole), whole];
  }
  if (value >= 20) return [String(Math.round(value)), Math.round(value)];
  // Never zero: the ingredient would seem to be out of the recipe.
  if (value < 0.1) return ["menos de 0,1", value];

  const whole = Math.floor(value);
  const rest = value - whole;
  const [near, symbol] = fractions.reduce((best, option) =>
    Math.abs(option[0] - rest) < Math.abs(best[0] - rest) ? option : best,
  );
  // The margin of error covers 0.3 - 0.25, which is a little more than 0.05 in binary.
  if (Math.abs(near - rest) <= FRACTION_TOLERANCE + 1e-9) {
    const rounded = whole + near;
    return symbol
      ? [`${whole || ""}${symbol}`, rounded]
      : [String(rounded), rounded];
  }
  return [decimal.format(value), value];
}

/** Quantity of an ingredient for the kitchen. "factor" is the wanted servings over the original. */
export function formatQuantity(
  quantity: number | null,
  unit: Unit | null,
  factor = 1,
): string {
  if (quantity === null) return "a gosto";
  const [text, value] = roundForKitchen(quantity * factor, unit);
  return unit === null
    ? text
    : `${text} ${unitNames[unit][value >= 2 ? 1 : 0]}`;
}
