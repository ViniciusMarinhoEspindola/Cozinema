import type { SearchQuery } from "@/lib/api/client";
import { firstValue, parsePage, type SearchParams } from "@/lib/page-param";

export const filters = [
  { key: "", label: "Tudo", query: {} },
  { key: "filmes", label: "Filmes", query: { type: "Movie" } },
  { key: "series", label: "Séries", query: { type: "Series" } },
  { key: "animes", label: "Animes", query: { anime: true } },
  { key: "bebidas", label: "Bebidas", query: { category: "Drink" } },
] as const satisfies readonly {
  key: string;
  label: string;
  query: SearchQuery;
}[];

export type FilterKey = (typeof filters)[number]["key"];

/** What the address of the search page asks for. */
export type SearchAddress = { q: string; filter: FilterKey; page: number };

/** An invalid filter or page is ignored. */
export function parseSearchAddress(params: SearchParams): SearchAddress {
  const filter = firstValue(params.filtro);
  return {
    q: firstValue(params.q).trim(),
    filter: filters.find((option) => option.key === filter)?.key ?? "",
    page: parsePage(params.pagina),
  };
}

export function toApiQuery({ q, filter, page }: SearchAddress): SearchQuery {
  const query = filters.find((option) => option.key === filter)?.query;
  return { ...query, ...(q && { q }), page };
}

export function searchHref({
  q = "",
  filter = "",
  page = 1,
}: Partial<SearchAddress>): string {
  const params = new URLSearchParams();
  if (q) params.set("q", q);
  if (filter) params.set("filtro", filter);
  if (page > 1) params.set("pagina", String(page));
  return params.size > 0 ? `/busca?${params}` : "/busca";
}
