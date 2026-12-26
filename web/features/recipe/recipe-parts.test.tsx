import { renderToStaticMarkup } from "react-dom/server";
import { beforeEach, expect, test, vi } from "vitest";
import type { components } from "@/lib/api/schema";
import { Ingredients } from "./ingredients";
import { formatTimer } from "./labels";

let address = "";
vi.mock("next/navigation", () => ({
  useSearchParams: () => new URLSearchParams(address),
}));
beforeEach(() => {
  address = "";
});

const ingredient = {
  name: "batata",
  quantity: 400,
  unit: "Gram",
  note: null,
  substitute: null,
};
const withSubstitute = {
  ...ingredient,
  unit: "Gram",
  substitute: "mandioca",
} as const;

test("the servings of the address change only the quantities, with a warning", () => {
  const render = () =>
    renderToStaticMarkup(
      <Ingredients ingredients={[withSubstitute]} originalServings={2} />,
    );

  expect(render()).toContain("400 g");
  expect(render()).toContain("Não achou? Use mandioca.");
  expect(render()).not.toContain("receita original");

  address = "porcoes=3";
  expect(render()).toContain("600 g");
  expect(render()).toContain("3 porções");
  expect(render()).toContain("original, para 2 porções");
});

test.each([
  [480, "8 min"],
  [30, "30 s"],
  [90, "1 min 30 s"],
])("timer of %i s is %s", (seconds, text) => {
  expect(formatTimer(seconds)).toBe(text);
});
