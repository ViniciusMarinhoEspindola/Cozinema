import { connection } from "next/server";
import { cookies } from "next/headers";
import { cache } from "react";
import { SESSION_COOKIE } from "@/lib/session";
import { apiOrigin } from "./origin";
import type { components, operations } from "./schema";

type Schemas = components["schemas"];
export type SearchQuery = NonNullable<operations["Search"]["parameters"]["query"]>;

/** Expected outcomes of a read. The page decides what to show for each one. */
export type ApiResult<T> =
  | { status: "ok"; data: T }
  | { status: "signed-out" }
  | { status: "forbidden" }
  | { status: "not-found" }
  | { status: "invalid" }
  | { status: "unavailable" };

// Longer than the limit of the API for a query (8 s), so its own error arrives first.
const TIMEOUT_MS = 10_000;

function apiUrl(path: string, query: Record<string, string | number | boolean | undefined> = {}) {
  const url = new URL(`/api/v1${path}`, apiOrigin());
  for (const [name, value] of Object.entries(query)) {
    if (value !== undefined) url.searchParams.set(name, String(value));
  }
  return url;
}

async function read<T>(
  url: URL,
  session?: string,
): Promise<ApiResult<T>> {
  // Next.js also renders without a visitor, to prepare the page, and cancels what is pending.
  // Waiting here keeps that from looking like a failure of the API.
  await connection();
  try {
    const response = await fetch(url, {
      cache: "no-store",
      headers: { Accept: "application/json", ...(session && { Cookie: session }) },
      signal: AbortSignal.timeout(TIMEOUT_MS),
    });
    if (response.ok) return { status: "ok", data: (await response.json()) as T };
    if (response.status === 401) return { status: "signed-out" };
    if (response.status === 403) return { status: "forbidden" };
    if (response.status === 404) return { status: "not-found" };
    if (response.status === 400) return { status: "invalid" };
    // The query stays out of the log: it is what the person typed.
    console.error(`API answered ${response.status} to ${url.pathname}`);
  } catch (error) {
    console.error(`API did not answer ${url.pathname}:`, error instanceof Error ? error.name : "");
  }
  return { status: "unavailable" };
}

export function searchDishes(query: SearchQuery) {
  return read<Schemas["SearchResults"]>(apiUrl("/search", query));
}

// "cache" shares the answer inside one request, between the page and its metadata.
export const getTitle = cache((slug: string, page: number) =>
  read<Schemas["TitleDetails"]>(apiUrl(`/titles/${encodeURIComponent(slug)}`, { page })),
);

export const getDish = cache((slug: string) =>
  read<Schemas["DishDetails"]>(apiUrl(`/dishes/${encodeURIComponent(slug)}`)),
);

export const getRecipe = cache((id: string) =>
  read<Schemas["RecipeDetails"]>(apiUrl(`/recipes/${encodeURIComponent(id)}`)),
);

/** For who opened the page. The other reads are public and do not send the session. */
async function readSignedIn<T>(url: URL): Promise<ApiResult<T>> {
  const session = (await cookies()).get(SESSION_COOKIE);
  if (!session) return { status: "signed-out" };
  return read(url, `${session.name}=${session.value}`);
}

/** Account of who opened the page. */
export function getAccount() {
  return readSignedIn<Schemas["AccountDetails"]>(apiUrl("/me"));
}

export type AdminList = "titles" | "ingredients" | "dishes" | "recipes";
type AdminListItem = {
  titles: Schemas["AdminTitleItem"];
  ingredients: Schemas["AdminIngredient"];
  dishes: Schemas["AdminDishItem"];
  recipes: Schemas["AdminRecipeItem"];
};
type AdminItem = {
  titles: Schemas["AdminTitle"];
  ingredients: Schemas["AdminIngredient"];
  dishes: Schemas["AdminDish"];
  recipes: Schemas["AdminRecipe"];
};
export type PagedList<T> = { items: T[]; page: number; pageSize: number; total: number };

/** Recipes with changes that are not on the site, the oldest first. */
export function listOpenDrafts(query: { q?: string; page: number }) {
  return readSignedIn<PagedList<Schemas["AdminRecipeItem"]>>(
    apiUrl("/admin/recipes", { ...query, hasDraft: true }),
  );
}

/** What the administration maintains, including what is not on the site. */
export function listAdminItems<K extends AdminList>(list: K, query: { q?: string; page: number }) {
  return readSignedIn<PagedList<AdminListItem[K]>>(apiUrl(`/admin/${list}`, query));
}

// Shared between the page and its metadata.
const readAdminItem = cache((list: AdminList, id: string) =>
  readSignedIn<unknown>(apiUrl(`/admin/${list}/${encodeURIComponent(id)}`)),
);

export function getAdminItem<K extends AdminList>(list: K, id: string) {
  return readAdminItem(list, id) as Promise<ApiResult<AdminItem[K]>>;
}
