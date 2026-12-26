import type { MetadataRoute } from "next";
import { getDish, searchDishes } from "@/lib/api/client";
import { absoluteUrl } from "@/lib/site";

const PAGE_SIZE = 50;
const DISHES_AT_ONCE = 5;

/**
 * Every public page. A failure is an error: a shorter list would tell search engines that the
 * missing pages are gone.
 */
export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const slugs = await listDishes();
  const titles = new Set<string>();
  const recipes: string[] = [];

  for (let start = 0; start < slugs.length; start += DISHES_AT_ONCE) {
    const results = await Promise.all(
      slugs.slice(start, start + DISHES_AT_ONCE).map(getDish),
    );
    for (const result of results) {
      // It may have left the site after the list was read.
      if (result.status === "not-found") continue;
      if (result.status !== "ok")
        throw new Error("The sitemap needs every dish.");
      result.data.appearances.forEach((appearance) =>
        titles.add(appearance.title.slug),
      );
      recipes.push(...result.data.recipes.map((recipe) => recipe.id));
    }
  }

  return [
    "/",
    ...[...titles].map((slug) => `/obras/${slug}`),
    ...slugs.map((slug) => `/pratos/${slug}`),
    ...recipes.map((id) => `/receitas/${id}`),
  ].map((path) => ({ url: absoluteUrl(path) }));
}

async function listDishes(): Promise<string[]> {
  const slugs = new Set<string>();
  for (let page = 1; ; page++) {
    const result = await searchDishes({ page, pageSize: PAGE_SIZE });
    if (result.status !== "ok")
      throw new Error("The sitemap needs the list of dishes.");
    result.data.items.forEach((dish) => slugs.add(dish.slug));
    if (page * PAGE_SIZE >= result.data.total) return [...slugs];
  }
}
