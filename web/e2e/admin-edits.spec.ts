import { expect, type Page, test } from "@playwright/test";
import { add, field, signInAsAdmin, sql, title } from "./helpers";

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

async function publishRecipe(page: Page, dishId: string, suffix: string) {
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
}

/** As in a slow connection, until the answer is called. */
async function hold(page: Page, method: string, address: string) {
  let release = () => {};
  const released = new Promise<void>((resolve) => (release = resolve));
  await page.route(address, async (route) => {
    if (route.request().method() === method) await released;
    await route.fallback();
  });
  return release;
}

/** Keeps the page as it was after a save. */
async function holdRefresh(page: Page) {
  let release = () => {};
  const released = new Promise<void>((resolve) => (release = resolve));
  await page.route("**/admin/**", async (route) => {
    if (route.request().headers()["rsc"]) await released;
    await route.fallback();
  });
  return release;
}

/** The API saves it, and the connection ends before the answer. */
async function loseAnswer(page: Page, method: string, address: string) {
  await page.route(
    address,
    async (route) => {
      expect(route.request().method()).toBe(method);
      await route.fetch();
      await route.abort();
    },
    { times: 1 },
  );
}

/** The API cannot read a status that does not exist, so it only fails for this dish, which needs a scene. */
function breakDish(id: string) {
  sql(
    `ALTER TABLE appearances DROP CONSTRAINT IF EXISTS ck_appearances_timing_status;
    UPDATE appearances SET timing_status = 'Broken' WHERE dish_id = '${id}'`,
  );
}

function repairDish(id: string) {
  sql(
    `UPDATE appearances SET timing_status = 'Unverified' WHERE dish_id = '${id}'`,
  );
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

  // The error was about the other one.
  await page
    .getByRole("button", { name: "Trocar obra: Obra Refilmada" })
    .click();
  await field(page, "Obra").fill("obra refilmada");
  await page
    .getByRole("button", { name: "Obra Refilmada Filme, 1994" })
    .click();
  await expect(chosen).toContainText("Filme, 1994");
  await expect(chosen).not.toContainText("apagada");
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
  await publishRecipe(page, id, "do endereço");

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

  await loseAnswer(page, "POST", "**/appearances");
  const save = page.getByRole("button", { name: "Adicionar", exact: true });
  await save.click();
  await expect(page.getByText("O Cozinema não respondeu agora")).toBeVisible();
  await save.click();
  await expect(page.getByText("Já existe outro item igual.")).toBeVisible();
  await expect(page.getByText("Sem minuto")).toHaveCount(1);
});

test("deleting a scene right after saving it is not a conflict", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-delete");
  const { id: titleId } = await add(
    page,
    "titles",
    title("Obra Breve", "obra-breve"),
  );
  const { id } = await add(page, "dishes", dish("Prato Breve", "prato-breve"));
  await add(
    page,
    `dishes/${id}/appearances`,
    scene(titleId, { mediaVersion: "Blu-ray", startsAtSeconds: 60 }),
  );
  await page.goto(`/admin/pratos/${id}`);
  await page.getByText("falta conferir").click();
  const release = await holdRefresh(page);
  await page
    .locator("details", { hasText: "Obra Breve" })
    .getByLabel("Minuto em que começa (opcional)")
    .fill("2:00");
  await page.getByRole("button", { name: "Salvar cena" }).click();
  await expect(page.getByText("Salvo.", { exact: true })).toBeVisible();
  // It would confirm a time that is not the one on the page.
  await expect(
    page.getByRole("button", { name: "Conferir o minuto 1:00" }),
  ).toBeDisabled();

  await page.getByRole("button", { name: "Apagar cena" }).click();
  await page.getByRole("button", { name: "Apagar", exact: true }).click();
  release();
  await expect(page.getByText("Sem uma cena, o prato fica fora")).toBeVisible();
});

test("what was typed stays when the page cannot be loaded again", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-refresh");
  await add(page, "titles", title("Obra Instável", "obra-instavel"));
  const { id } = await add(
    page,
    "dishes",
    dish("Prato Instável", "prato-instavel"),
  );
  await page.goto(`/admin/pratos/${id}`);
  await field(page, "Nome").fill("Ainda digitando");
  await page.getByText("Adicionar cena").click();
  await field(page, "Obra").fill("obra instável");
  await page.getByRole("button", { name: "Obra Instável" }).click();

  const release = await holdRefresh(page);
  await page.getByRole("button", { name: "Adicionar", exact: true }).click();
  await expect(page.getByText("Cena adicionada.")).toBeVisible();
  breakDish(id);
  release();
  await expect(
    page.getByText("Não foi possível atualizar esta página"),
  ).toBeVisible();
  await expect(field(page, "Nome")).toHaveValue("Ainda digitando");

  // The session ended too.
  const cookies = await page.context().cookies();
  await page.context().clearCookies();
  await page.getByRole("button", { name: "Atualizar" }).click();
  await expect(page.getByText("Sua sessão terminou.")).toBeVisible();
  await expect(field(page, "Nome")).toHaveValue("Ainda digitando");
  await page.context().addCookies(cookies);

  repairDish(id);
  await page.getByRole("button", { name: "Atualizar" }).click();
  await expect(page.getByText("Sem minuto")).toBeVisible();
  await expect(
    page.getByText("Não foi possível atualizar esta página"),
  ).toHaveCount(0);
  await page.getByRole("button", { name: "Salvar", exact: true }).click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Ainda digitando",
  );
});

test("Enter in the name sends the suggested address, and an own one stays", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-enter");
  await page.goto("/admin/obras/nova");
  await field(page, "Filme").check();
  await field(page, "Nome").pressSequentially("Obra do Enter");
  await expect(field(page, "Endereço")).toHaveValue("obra-do-enter");
  await field(page, "Nome").press("Enter");
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Obra do Enter",
  );

  await page.goto("/admin/obras/nova");
  await field(page, "Endereço").fill("meu-endereco");
  await field(page, "Nome").pressSequentially("Outra");
  await expect(field(page, "Endereço")).toHaveValue("meu-endereco");
});

test("a section opened before the scripts arrive has its form", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-early");
  const { id } = await add(page, "dishes", dish("Prato Cedo", "prato-cedo"));
  let release = () => {};
  const released = new Promise<void>((resolve) => (release = resolve));
  await page.route("**/_next/static/**/*.js*", async (route) => {
    await released;
    await route.continue();
  });
  await page.goto(`/admin/pratos/${id}`, { waitUntil: "commit" });
  await page.getByText("Adicionar cena").click();
  await expect(page.locator("details[open]")).toHaveCount(1);
  await expect(field(page, "Obra")).toHaveCount(0);
  release();
  await expect(field(page, "Obra")).toBeVisible();
});

test("leaving while an item is created does not bring the person back", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-leave");
  await page.goto("/admin/obras/nova");
  await field(page, "Nome").fill("Obra Demorada");
  await field(page, "Filme").check();
  const release = await hold(page, "POST", "**/api/v1/admin/titles");
  await page.getByRole("button", { name: "Criar obra" }).click();
  await page.getByRole("link", { name: "Obras" }).click();
  await expect(page.getByRole("dialog")).toContainText(
    "ainda pode ser gravado",
  );
  await page.getByRole("button", { name: "Sair sem salvar" }).click();
  await expect(page).toHaveURL(/\/admin\/obras$/);

  release();
  // The list shows it, which is after the moment when the person was taken away.
  await field(page, "Buscar por nome").fill("demorada");
  await field(page, "Buscar por nome").press("Enter");
  await expect(page.getByRole("link", { name: "Obra Demorada" })).toBeVisible();
  await expect(page).toHaveURL(/\/admin\/obras\?q=demorada/);
});

test("an address refused because the dish went to the site goes back", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-published");
  const { id: titleId } = await add(
    page,
    "titles",
    title("Obra Publicada", "obra-publicada"),
  );
  const { id } = await add(
    page,
    "dishes",
    dish("Prato Publicado", "prato-publicado"),
  );
  await add(page, `dishes/${id}/appearances`, scene(titleId));
  await page.goto(`/admin/pratos/${id}`);
  await field(page, "Nome").fill("Prato Já Publicado");
  await field(page, "Endereço").fill("outro-publicado");
  await publishRecipe(page, id, "publicada");

  const save = page.getByRole("button", { name: "Salvar", exact: true });
  await save.click();
  await expect(field(page, "Endereço")).toBeFocused();
  await expect(field(page, "Endereço")).not.toBeEditable();
  await expect(field(page, "Endereço")).toHaveValue("prato-publicado");
  await expect(field(page, "Nome")).toHaveValue("Prato Já Publicado");
  await save.click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Prato Já Publicado",
  );
});

test("leaving while an item is deleted does not bring the person back", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-gone");
  const { id } = await add(
    page,
    "titles",
    title("Obra Apagada", "obra-apagada"),
  );
  await page.goto(`/admin/obras/${id}`);
  const release = await hold(page, "DELETE", "**/api/v1/admin/titles/**");
  await page.getByRole("button", { name: "Apagar obra" }).click();
  await page.getByRole("button", { name: "Apagar", exact: true }).click();
  await page.getByRole("link", { name: "Ingredientes" }).click();
  await page.getByRole("link", { name: "Novo ingrediente" }).click();
  await field(page, "Nome").fill("Ainda digitando");

  // What comes after the answer is a new version of a page: this one, or the one the person was taken to.
  const loaded = page.waitForResponse(
    (response) =>
      response.request().headers()["next-router-prefetch"] === undefined &&
      response.request().headers()["rsc"] !== undefined,
  );
  release();
  await (await loaded).finished();
  await field(page, "soja").check();
  await expect(page).toHaveURL(/\/admin\/ingredientes\/novo$/);
  await expect(field(page, "Nome")).toHaveValue("Ainda digitando");
});

test("discarding a form that is behind does not undo the last save", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-behind");
  const { id: titleId } = await add(
    page,
    "titles",
    title("Obra Atrasada", "obra-atrasada"),
  );
  const { id } = await add(
    page,
    "dishes",
    dish("Prato Atrasado", "prato-atrasado"),
  );
  await add(page, `dishes/${id}/appearances`, scene(titleId));
  await page.goto("/admin/pratos?q=atrasado");
  await page.getByRole("link", { name: "Prato Atrasado" }).click();
  const name = field(page, "Nome");
  const terms = field(page, "Outras palavras para a busca (opcional)");
  const save = page.getByRole("button", { name: "Salvar", exact: true });

  const release = await holdRefresh(page);
  await name.fill("Prato em Dia");
  await save.click();
  await expect(page.getByText("Salvo.", { exact: true })).toBeVisible();
  breakDish(id);
  release();
  await expect(
    page.getByText("Não foi possível atualizar esta página"),
  ).toBeVisible();
  await terms.fill("descartado");
  await page.getByRole("link", { name: "Obras" }).click();
  await page.getByRole("button", { name: "Sair sem salvar" }).click();
  await expect(page).toHaveURL(/\/admin\/obras$/);
  await page.goBack();
  await expect(name).toHaveValue("Prato Atrasado");

  await terms.fill("outra palavra");
  repairDish(id);
  await save.click();
  await expect(page.getByText("Este item mudou")).toBeFocused();
  await page.getByRole("button", { name: "Recarregar" }).click();
  await expect(name).toHaveValue("Prato em Dia");
  await terms.fill("outra palavra");
  await save.click();
  await expect(page.getByText("Salvo.", { exact: true })).toBeVisible();
});

test("after a lost answer, nobody else is blamed and the list is up to date", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-unanswered");
  const { id } = await add(
    page,
    "titles",
    title("Série sem Resposta", "serie-sem-resposta", "Series"),
  );
  await page.goto(`/admin/obras/${id}`);
  await page.getByText("Adicionar episódio").click();
  await field(page, "Temporada").fill("1");
  await field(page, "Episódio").fill("5");
  await loseAnswer(page, "POST", "**/episodes");
  const create = page.getByRole("button", { name: "Adicionar", exact: true });
  await create.click();
  await expect(page.getByText("O Cozinema não respondeu agora")).toBeVisible();
  await create.click();
  await expect(
    page.getByText("Esta temporada já tem este episódio."),
  ).toBeVisible();
  await expect(page.getByText("T1 E5", { exact: true })).toBeVisible();

  await field(page, "Nome").fill("Série com Resposta");
  await loseAnswer(page, "PUT", "**/api/v1/admin/titles/**");
  const save = page.getByRole("button", { name: "Salvar", exact: true });
  await save.click();
  await expect(page.getByText("O Cozinema não respondeu agora")).toBeVisible();
  await save.click();
  await expect(
    page.getByText("pode ter sido pela sua tentativa anterior"),
  ).toBeFocused();
  await page.getByRole("button", { name: "Recarregar" }).click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Série com Resposta",
  );
});

test("a link followed while saving is not forgotten when the save ends", async ({
  page,
}) => {
  await signInAsAdmin(page, "edits-link");
  const { id } = await add(
    page,
    "titles",
    title("Obra do Link", "obra-do-link"),
  );
  await page.goto(`/admin/obras/${id}`);
  await field(page, "Nome").fill("Obra Salva no Link");
  let release = await hold(page, "PUT", "**/api/v1/admin/titles/**");
  await page.getByRole("button", { name: "Salvar", exact: true }).click();
  await page.getByRole("link", { name: "Pratos" }).click();
  await expect(page.getByRole("dialog")).toContainText("sendo salvo agora");
  release();
  await expect(page).toHaveURL(/\/admin\/pratos$/);

  // Not to the new item either.
  await page.goto("/admin/obras/nova");
  await field(page, "Nome").fill("Obra Criada no Link");
  await field(page, "Filme").check();
  release = await hold(page, "POST", "**/api/v1/admin/titles");
  await page.getByRole("button", { name: "Criar obra" }).click();
  await page.getByRole("link", { name: "Obras" }).click();
  await expect(page.getByRole("dialog")).toBeVisible();
  release();
  await expect(
    page.getByRole("link", { name: "Obra Criada no Link" }),
  ).toBeVisible();
  await expect(page).toHaveURL(/\/admin\/obras$/);
});
