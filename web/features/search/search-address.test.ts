import { expect, test } from "vitest";
import { parseSearchAddress, searchHref, toApiQuery } from "./search-address";

test("reads text, filter and page", () => {
  expect(
    parseSearchAddress({ q: " lámen ", filtro: "animes", pagina: "2" }),
  ).toEqual({
    q: "lámen",
    filter: "animes",
    page: 2,
  });
});

test.each([
  {},
  { q: "", filtro: "", pagina: "" },
  { filtro: "Movie", pagina: "x" },
])("%j falls back to everything", (params) => {
  expect(parseSearchAddress(params)).toEqual({ q: "", filter: "", page: 1 });
});

test.each([
  ["", {}],
  ["filmes", { type: "Movie" }],
  ["series", { type: "Series" }],
  ["animes", { anime: true }],
  ["bebidas", { category: "Drink" }],
] as const)("filter %j is sent to the API as %j", (filter, query) => {
  expect(toApiQuery({ q: "", filter, page: 1 })).toEqual({ ...query, page: 1 });
});

test("the address goes back to the same search", () => {
  const address = { q: "pão & queijo", filter: "filmes", page: 3 } as const;
  const params = Object.fromEntries(
    new URL(searchHref(address), "http://x").searchParams,
  );

  expect(parseSearchAddress(params)).toEqual(address);
});

test("the default search has a short address", () => {
  expect(searchHref({ q: "", filter: "", page: 1 })).toBe("/busca");
});
