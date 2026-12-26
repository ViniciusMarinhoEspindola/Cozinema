import { renderToStaticMarkup } from "react-dom/server";
import { expect, test } from "vitest";
import { Button } from "./button";
import { ChipLink } from "./chip-link";

test("button does not submit a form unless asked to", () => {
  expect(renderToStaticMarkup(<Button>Abrir</Button>)).toContain(
    'type="button"',
  );
  expect(renderToStaticMarkup(<Button type="submit">Buscar</Button>)).toContain(
    'type="submit"',
  );
});

test("only the selected chip is announced as current", () => {
  const chip = (selected: boolean) =>
    renderToStaticMarkup(
      <ChipLink href="/busca" selected={selected}>
        Filmes
      </ChipLink>,
    );

  expect(chip(true)).toContain('aria-current="true"');
  expect(chip(false)).not.toContain("aria-current");
});
