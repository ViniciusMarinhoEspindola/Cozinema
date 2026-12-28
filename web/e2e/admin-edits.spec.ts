import { expect, type Page, test } from "@playwright/test";
import { add, field, signInAsAdmin, title } from "./helpers";

const dish = (name: string, slug: string) => ({
  name,
  slug,
  category: "Food",
  illustration: "generic",
  searchTerms: null,
});

const scene = (titleId: string, changes: object = {}) => ({
  titleId,
  episodeId: null,
  scene: null,
  mediaVersion: null,
  startsAtSeconds: null,
  ...changes,
});

/** Keeps the page as it was after a save, as in a slow connection, until the answer is called. */
async function holdRefresh(page: Page) {
  let release = () => {};
  const released = new Promise<void>((resolve) => (release = resolve));
  await page.route("**/admin/**", async (route) => {
    if (route.request().headers()["rsc"]) await released;
    await route.continue();
  });
  return release;
}

test("saving again before the page is updated is not a conflict", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-quick");
  const { id } = await add(page, "titles", title("Obra Rápida", "obra-rapida"));
  await page.goto(`/admin/obras/${id}`);
  const release = await holdRefresh(page);
  const save = page.getByRole("button", { name: "Salvar" });
  const original = field(page, "Nome original (opcional)");

  for (const text of ["First", "Second"]) {
    await original.fill(text);
    await save.click();
    await expect(page.getByText("Salvo.", { exact: true })).toBeVisible();
  }
  await original.fill("Third");
  release();
  await field(page, "Nome").fill("Obra Bem Rápida");
  await save.click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Obra Bem Rápida",
  );
  await expect(original).toHaveValue("Third");
});

test("verifying a time keeps what is being typed, and it can be saved", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-verify");
  const { id: titleId } = await add(
    page,
    "titles",
    title("Obra Conferida", "obra-conferida"),
  );
  const { id } = await add(
    page,
    "dishes",
    dish("Prato Conferido", "prato-conferido"),
  );
  await add(
    page,
    `dishes/${id}/appearances`,
    scene(titleId, { mediaVersion: "Blu-ray", startsAtSeconds: 3750 }),
  );
  await page.goto(`/admin/pratos/${id}`);
  await page.getByText("1:02:30, falta conferir").click();
  const text = page
    .locator("details", { hasText: "Obra Conferida" })
    .getByLabel("O que acontece (opcional)");
  await text.fill("Ainda digitando");
  await page.getByRole("button", { name: "Conferir o minuto" }).click();
  await page.getByRole("button", { name: "Sim, conferi no vídeo" }).click();
  await expect(page.getByText(/1:02:30, conferido em/)).toBeVisible();
  await expect(text).toHaveValue("Ainda digitando");

  await page.getByRole("button", { name: "Salvar cena" }).click();
  await expect(page.getByText("Salvo.", { exact: true })).toBeVisible();
  await expect(page.getByText(/1:02:30, conferido em/)).toBeVisible();
});

test("titles with the same name are told apart, and a deleted one is pointed out", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-picker");
  await add(page, "titles", {
    ...title("Obra Refilmada", "obra-refilmada-1994"),
    year: 1994,
  });
  const remake = await add(page, "titles", {
    ...title("Obra Refilmada", "obra-refilmada-2019"),
    year: 2019,
  });
  const { id } = await add(
    page,
    "dishes",
    dish("Prato Refilmado", "prato-refilmado"),
  );
  await page.goto(`/admin/pratos/${id}`);
  await page.getByText("Adicionar cena").click();
  await field(page, "Obra").fill("obra refilmada");
  await expect(
    page.getByRole("button", { name: "Obra Refilmada Filme, 1994" }),
  ).toBeVisible();
  await page
    .getByRole("button", { name: "Obra Refilmada Filme, 2019" })
    .click();
  const chosen = page.getByRole("group", { name: "Obra" });
  await expect(chosen).toContainText("Filme, 2019");

  const deleted = await page.evaluate(
    async ([id, version]) =>
      (
        await fetch(`/api/v1/admin/titles/${id}?version=${version}`, {
          method: "DELETE",
        })
      ).status,
    [remake.id, remake.version] as const,
  );
  expect(deleted).toBe(204);
  await page.getByRole("button", { name: "Adicionar", exact: true }).click();
  await expect(chosen).toContainText("Ela pode ter sido apagada");
  await expect(
    page.getByRole("button", { name: "Trocar obra: Obra Refilmada" }),
  ).toBeFocused();
});

test("leaving without saving discards every form of the page", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-discard");
  const { id } = await add(
    page,
    "dishes",
    dish("Prato Descartado", "prato-descartado"),
  );
  await page.goto("/admin/pratos?q=descartado");
  await page.getByRole("link", { name: "Prato Descartado" }).click();
  await expect(page).toHaveURL(new RegExp(`${id}$`));
  await field(page, "Nome").fill("Outro nome");
  await page.getByText("Adicionar cena").click();
  const text = field(page, "O que acontece (opcional)");
  await text.fill("Texto descartado");

  await page.getByRole("link", { name: "Obras" }).click();
  await page.getByRole("button", { name: "Sair sem salvar" }).click();
  await expect(page).toHaveURL(/\/admin\/obras$/);
  await page.goBack();
  await expect(field(page, "Nome")).toHaveValue("Prato Descartado");
  await expect(text).toHaveValue("");
});

test("an address typed before the dish is on the site does not lock the form", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-address");
  await add(page, "titles", title("Obra do Endereço", "obra-do-endereco"));
  const { id } = await add(
    page,
    "dishes",
    dish("Prato do Endereço", "prato-do-endereco"),
  );
  const ingredient = await add(page, "ingredients", {
    name: "Ingrediente do endereço",
    allergens: [],
    allergensReviewed: true,
  });
  const recipe = await add(page, "recipes", {
    dishId: id,
    name: "Receita do Endereço",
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

  await page.goto(`/admin/pratos/${id}`);
  await field(page, "Endereço").fill("outro-endereco");
  await field(page, "Nome").fill("Prato com Outro Nome");
  await page.getByText("Adicionar cena").click();
  await field(page, "Obra").fill("obra do endereço");
  await page.getByRole("button", { name: "Obra do Endereço" }).click();
  await page.getByRole("button", { name: "Adicionar", exact: true }).click();

  await expect(field(page, "Endereço")).not.toBeEditable();
  await expect(field(page, "Endereço")).toHaveValue("prato-do-endereco");
  await expect(field(page, "Nome")).toHaveValue("Prato com Outro Nome");
  await page.getByRole("button", { name: "Salvar", exact: true }).click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Prato com Outro Nome",
  );
});

test("trying again after a lost answer does not repeat the scene", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-lost");
  await add(page, "titles", title("Obra Perdida", "obra-perdida"));
  const { id } = await add(
    page,
    "dishes",
    dish("Prato Perdido", "prato-perdido"),
  );
  await page.goto(`/admin/pratos/${id}`);
  await page.getByText("Adicionar cena").click();
  await field(page, "Obra").fill("obra perdida");
  await page.getByRole("button", { name: "Obra Perdida" }).click();

  // The API saves it, and the connection ends before the answer.
  await page.route(
    "**/appearances",
    async (route) => {
      await route.fetch();
      await route.abort();
    },
    { times: 1 },
  );
  const save = page.getByRole("button", { name: "Adicionar", exact: true });
  await save.click();
  await expect(page.getByText("O Cozinema não respondeu agora")).toBeVisible();
  await save.click();
  await expect(page.getByText("Já existe outro item igual.")).toBeVisible();
  await expect(page.getByText("Sem minuto")).toHaveCount(1);
});
