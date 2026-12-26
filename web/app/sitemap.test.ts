import { beforeEach, expect, test, vi } from "vitest";
import { getDish, searchDishes } from "@/lib/api/client";
import sitemap from "./sitemap";

vi.mock("@/lib/api/client", () => ({
  getDish: vi.fn(),
  searchDishes: vi.fn(),
}));

const dishes = Array.from({ length: 51 }, (_, index) => `prato-${index}`);

beforeEach(() => {
  vi.stubEnv("SITE_URL", "https://site.test");
  vi.mocked(searchDishes).mockImplementation(
    async ({ page = 1, pageSize = 20 }) => ({
      status: "ok",
      data: {
        items: dishes
          .slice((page - 1) * pageSize, page * pageSize)
          .map((slug) => ({ slug })),
        total: dishes.length,
      } as never,
    }),
  );
  vi.mocked(getDish).mockImplementation(async (slug) => ({
    status: "ok",
    data: {
      appearances: [
        { title: { slug: "aurora" } },
        { title: { slug: "boreal" } },
      ],
      recipes: [{ id: `receita-de-${slug}` }],
    } as never,
  }));
});

test("lists every page once, going through all the pages of the search", async () => {
  const urls = (await sitemap()).map((entry) => entry.url);

  expect(urls).toHaveLength(1 + 2 + 51 + 51);
  expect(new Set(urls).size).toBe(urls.length);
  expect(urls).toContain("https://site.test/");
  expect(urls).toContain("https://site.test/obras/boreal");
  expect(urls).toContain("https://site.test/pratos/prato-50");
  expect(urls).toContain("https://site.test/receitas/receita-de-prato-50");
});

test("fails instead of leaving pages out", async () => {
  vi.mocked(getDish).mockResolvedValueOnce({ status: "unavailable" });
  await expect(sitemap()).rejects.toThrow();

  vi.mocked(searchDishes).mockResolvedValueOnce({ status: "unavailable" });
  await expect(sitemap()).rejects.toThrow();
});

test("a dish that has just left the site is not a failure", async () => {
  vi.mocked(getDish).mockResolvedValueOnce({ status: "not-found" });
  await expect(sitemap()).resolves.toBeDefined();
});
