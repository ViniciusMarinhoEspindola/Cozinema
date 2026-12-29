import { execFileSync } from "node:child_process";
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

/** Straight to the database of scripts/browser-test.sh, for what no screen does. */
export function sql(statement: string) {
  return execFileSync(
    "docker",
    [
      ...["compose", "exec", "-T", "db"],
      ...["sh", "-c", 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "$0"'],
      statement,
    ],
    { cwd: "..", encoding: "utf8" },
  ).trim();
}

/**
 * There is no screen to change a role. The command of the API has its own tests, and starting it in each
 * test would be slow, so this goes straight to the database.
 */
export async function signInAsAdmin(page: Page, account: string) {
  await signIn(page, account);
  expect(
    sql(
      `UPDATE users SET role = 'Administrator' WHERE google_subject = 'fake-${account}'`,
    ),
  ).toBe("UPDATE 1");
}

/** Next.js keeps the last pages hidden, and a form there has the same labels. */
export function field(page: Page, label: string) {
  return page.getByLabel(label, { exact: true }).filter({ visible: true });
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
  // After a link, Next.js shows the page a moment before its title.
  await expect(page).toHaveTitle(/\S/);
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

/** For what the test only needs to exist. */
export async function add(page: Page, path: string, body: object) {
  const answer = await page.evaluate(
    async ([address, content]) => {
      const response = await fetch(`/api/v1/admin/${address}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: content,
      });
      return { ok: response.ok, item: await response.json() };
    },
    [path, JSON.stringify(body)] as const,
  );
  expect(answer.ok).toBe(true);
  return answer.item as {
    id: string;
    version: number;
    draft?: { version: number };
  };
}

export const title = (name: string, slug: string, type = "Movie") => ({
  name,
  slug,
  type,
  originalName: null,
  isAnime: false,
  year: null,
});

export const dish = (name: string, slug: string) => ({
  name,
  slug,
  category: "Food",
  illustration: "generic",
  searchTerms: null,
});

export const scene = (titleId: string, changes: object = {}) => ({
  titleId,
  episodeId: null,
  scene: null,
  mediaVersion: null,
  startsAtSeconds: null,
  ...changes,
});

/** With one ingredient and one step. */
export async function publishRecipe(
  page: Page,
  dishId: string,
  suffix: string,
) {
  const ingredient = await add(page, "ingredients", {
    name: `Ingrediente ${suffix}`,
    allergens: [],
    allergensReviewed: true,
  });
  const recipe = await add(page, "recipes", {
    dishId,
    name: `Receita ${suffix}`,
    description: null,
    servings: 1,
    minutes: 1,
    difficulty: "Easy",
    containsAlcohol: false,
    ingredients: [
      {
        ingredientId: ingredient.id,
        quantity: null,
        unit: null,
        note: null,
        substitute: null,
      },
    ],
    steps: [{ text: "Misture.", timerSeconds: null }],
  });
  await add(
    page,
    `recipes/${recipe.id}/publish?version=${recipe.draft!.version}`,
    {},
  );
  return recipe.id;
}

/** Keeps the page as it was after a save. */
export async function holdRefresh(page: Page) {
  let release = () => {};
  const released = new Promise<void>((resolve) => (release = resolve));
  await page.route("**/admin/**", async (route) => {
    if (route.request().headers()["rsc"]) await released;
    await route.fallback();
  });
  return release;
}
