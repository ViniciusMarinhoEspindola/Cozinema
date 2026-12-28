import AxeBuilder from "@axe-core/playwright";
import { expect, type Locator, type Page } from "@playwright/test";

/** The ids of the recipes change with each database, so the tests start from the dish. */
export async function openRecipe(page: Page, dish: string, recipe: string) {
  await page.goto(`/pratos/${dish}`);
  await page.getByRole("link", { name: recipe }).click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(recipe);
}

export async function startCooking(page: Page) {
  await page.getByRole("link", { name: "Começar a cozinhar" }).click();
  await expectStep(page, 1);
}

export async function expectStep(page: Page, step: number) {
  await expect(page.getByRole("heading", { level: 1 })).toContainText(
    `Passo ${step} de `,
  );
}

/** The page of web/e2e/fake-google. Use a different account in each test: they run at the same time. */
export async function acceptAtGoogle(page: Page, account: string) {
  await page.getByLabel("Account").fill(account);
  await page.getByRole("button", { name: "Accept" }).click();
}

export async function signIn(page: Page, account: string) {
  await page.goto("/entrar");
  await page.getByRole("link", { name: "Continuar com o Google" }).click();
  await acceptAtGoogle(page, account);
  await expect(
    page.getByRole("link", { name: "Conta", exact: true }),
  ).toBeVisible();
}

/** Moves the focus with the keyboard, as a person would. */
export async function tabTo(page: Page, target: Locator) {
  await expect(target).toBeVisible();
  for (let presses = 0; presses < 40; presses++) {
    await page.keyboard.press("Tab");
    if (await target.evaluate((element) => element === document.activeElement))
      return;
  }
  throw new Error(`The keyboard does not reach ${target}.`);
}

export async function expectAccessible(page: Page) {
  const { violations } = await new AxeBuilder({ page })
    .withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"])
    .analyze();
  expect(
    violations.map(({ id, nodes }) => ({
      id,
      nodes: nodes.map((node) => node.failureSummary),
    })),
  ).toEqual([]);
}
