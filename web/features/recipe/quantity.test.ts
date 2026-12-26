import { expect, test } from "vitest";
import { formatQuantity } from "./quantity";

test.each([
  // Empty
  [null, null, 3, "a gosto"],
  // Gram and milliliter
  [450, "Milliliter", 1, "450 ml"],
  [25, "Milliliter", 1 / 2, "13 ml"],
  [120, "Gram", 1 / 3, "40 g"],
  [1, "Gram", 1 / 4, "1 g"],
  // From 20 on
  [2, "Drop", 12, "24 gotas"],
  [6.8, "Leaf", 3, "20 folhas"],
  // Fractions
  [0.5, null, 1, "½"],
  [1.5, "Cup", 1, "1½ xícara"],
  [1.75, "Cup", 1, "1¾ xícara"],
  [1, "Cup", 1 / 3, "⅓ xícara"],
  [2, "Tablespoon", 1 / 3, "⅔ colher de sopa"],
  [1, "Teaspoon", 1 / 4, "¼ colher de chá"],
  [0.3, "Cup", 1, "⅓ xícara"],
  [0.2, "Cup", 1, "¼ xícara"],
  [5, null, 1 / 2, "2½"],
  // Close to a whole number
  [0.97, "Can", 1, "1 lata"],
  [1.96, "Slice", 1, "2 fatias"],
  [1, "Cup", 1.04, "1 xícara"],
  // One decimal
  [1.6, "Cup", 1, "1,6 xícara"],
  [0.12, "Liter", 1, "0,1 litro"],
  // Too little, but never zero
  [1, "Can", 1 / 12, "menos de 0,1 lata"],
  // Plural from 2 on
  [2, "Tablespoon", 1, "2 colheres de sopa"],
  [1, "Package", 1, "1 pacote"],
  [1, "Shot", 12, "12 doses"],
] as const)("%j %s × %d is %s", (quantity, unit, factor, text) => {
  expect(formatQuantity(quantity, unit, factor)).toBe(text);
});
