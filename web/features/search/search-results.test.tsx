import { renderToStaticMarkup } from "react-dom/server";
import { expect, test } from "vitest";
import type { SearchAddress } from "./search-address";
import { SearchResults } from "./search-results";

const address: SearchAddress = { q: "lamen", filter: "filmes", page: 2 };
const dish = {
  slug: "lamen",
  name: "Lámen",
  category: "Food",
  illustration: "lamen",
  appearance: {
    title: {
      slug: "aurora",
      name: "Aurora",
      type: "Movie",
      isAnime: false,
      year: 2008,
    },
    season: null,
    episode: null,
  },
} as const;
const found = {
  items: [dish],
  page: 2,
  pageSize: 20,
  total: 41,
  approximate: false,
};

const render = (data: Partial<typeof found>) =>
  renderToStaticMarkup(
    <SearchResults
      address={address}
      result={{ status: "ok", data: { ...found, ...data } }}
    />,
  );

test("shows the dish and keeps text and filter between pages", () => {
  const html = render({});

  expect(html).toContain('href="/pratos/lamen"');
  expect(html).toContain("Filme, 2008");
  expect(html).toContain("Página 2 de 3");
  expect(html).toContain('href="/busca?q=lamen&amp;filtro=filmes"');
  expect(html).toContain(
    'href="/busca?q=lamen&amp;filtro=filmes&amp;pagina=3"',
  );
});

test("says when the results are only similar", () => {
  expect(render({ approximate: true })).toContain("resultados parecidos");
  expect(render({})).not.toContain("resultados parecidos");
});

test("nothing found offers every dish", () => {
  const html = render({ items: [], total: 0 });

  expect(html).toContain("Nenhum prato encontrado");
  expect(html).toContain('href="/busca"');
});

test("a page past the end offers the first one of the same search", () => {
  expect(render({ items: [] })).toContain(
    'href="/busca?q=lamen&amp;filtro=filmes"',
  );
});

test.each([
  ["invalid", "Busca longa demais"],
  ["unavailable", "Não foi possível carregar"],
] as const)("%s has its own message", (status, message) => {
  expect(
    renderToStaticMarkup(
      <SearchResults address={address} result={{ status }} />,
    ),
  ).toContain(message);
});
