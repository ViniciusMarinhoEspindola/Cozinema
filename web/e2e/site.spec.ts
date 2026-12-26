import { expect, test } from "@playwright/test";
import { openRecipe } from "./helpers";

test("finds a dish, shows its scene on request and opens a recipe", async ({
  page,
}) => {
  await page.goto("/");
  await page.getByRole("searchbox", { name: "Buscar" }).fill("chihiro");
  await page.getByRole("button", { name: "Buscar" }).click();
  await expect(page).toHaveURL(/\/busca\?q=chihiro$/);
  await page.getByRole("link", { name: "Onigiri" }).click();
  await expect(page).toHaveURL(/\/pratos\/onigiri$/);

  const summary = page.getByText("Mostrar a cena (contém spoiler)");
  const scene = page.locator("details p");
  await expect(summary).toBeVisible();
  await expect(scene).toBeHidden();
  await summary.click();
  await expect(scene).toBeVisible();

  await page.getByRole("link", { name: "Inspirada na cena" }).click();
  await expect(page).toHaveURL(/\/receitas\/[0-9a-f-]{36}$/);
  await expect(
    page.getByRole("heading", { name: "Ingredientes" }),
  ).toBeVisible();
});

test("the servings change the quantities and survive a reload", async ({
  page,
}) => {
  await openRecipe(page, "porco-assado-de-batata", "Inspirada na cena");
  const potato = page.getByRole("listitem").filter({ hasText: "800 g" });
  await expect(potato).toHaveCount(1);

  await page.getByRole("button", { name: "Mais porções" }).click();
  await page.getByRole("button", { name: "Mais porções" }).click();
  await expect(page).toHaveURL(/\?porcoes=6$/);
  await page.reload();

  await expect(page.getByRole("status")).toHaveText("6 porções");
  await expect(
    page.getByRole("listitem").filter({ hasText: "1200 g" }),
  ).toHaveCount(1);
  await expect(potato).toHaveCount(0);
});

for (const address of [
  "/pratos/nao-existe",
  "/obras/nao-existe",
  "/receitas/nao-existe",
  "/receitas/00000000-0000-0000-0000-000000000000/cozinhar",
  "/nao-existe",
]) {
  test(`${address} is not found and stays out of search engines`, async ({
    page,
  }) => {
    await page.goto(address);
    await expect(
      page.getByRole("heading", { name: "Não encontrado" }),
    ).toBeVisible();
    await expect(
      page.locator('meta[name="robots"][content*="noindex"]').first(),
    ).toBeAttached();
  });
}

test.describe("without JavaScript", () => {
  test.use({ javaScriptEnabled: false });

  test("the search works and leads to the recipe", async ({ page }) => {
    await page.goto("/");
    await page.getByRole("searchbox", { name: "Buscar" }).fill("lamen");
    await page.getByRole("button", { name: "Buscar" }).click();
    await expect(page).toHaveURL(/\/busca\?q=lamen$/);

    await page.getByRole("link", { name: "Lámen com presunto" }).click();
    await page.getByRole("link", { name: "Inspirada na cena" }).click();
    await expect(
      page.getByRole("heading", { name: "Ingredientes" }),
    ).toBeVisible();
  });
});
