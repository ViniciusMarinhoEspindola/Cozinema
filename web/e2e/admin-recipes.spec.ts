import { expect, type Page, test } from "@playwright/test";
import {
  add,
  dish,
  field,
  holdRefresh,
  publishRecipe,
  scene,
  signInAsAdmin,
  title,
} from "./helpers";

/** A dish that is on the site as soon as it has a published recipe. */
async function addDish(page: Page, name: string, slug: string) {
  const { id: titleId } = await add(
    page,
    "titles",
    title(`${name}: a obra`, `obra-${slug}`),
  );
  const { id } = await add(page, "dishes", dish(name, slug));
  await add(page, `dishes/${id}/appearances`, scene(titleId));
  return id;
}

const button = (page: Page, name: string) =>
  page.getByRole("button", { name, exact: true });

const line = (page: Page, name: string) =>
  page.getByRole("group", { name, exact: true });

async function publish(page: Page) {
  await page.getByRole("link", { name: "Ver a prévia para publicar" }).click();
  await button(page, "Publicar").click();
  await page
    .getByRole("dialog")
    .getByRole("button", { name: "Publicar" })
    .click();
}

test("creates a recipe, sees the preview and publishes it", async ({
  page,
}) => {
  await signInAsAdmin(page, "recipes-create");
  await addDish(page, "Sopa Criada", "sopa-criada");
  await add(page, "ingredients", {
    name: "Creme da sopa criada",
    allergens: ["Milk"],
    allergensReviewed: true,
  });

  await page.goto("/admin/receitas");
  await page.getByRole("link", { name: "Nova receita" }).click();
  await button(page, "Criar rascunho").click();
  await expect(field(page, "Prato")).toBeFocused();
  await field(page, "Prato").fill("sopa criada");
  await page
    .getByRole("button", { name: "Sopa Criada sopa-criada, fora do site" })
    .click();
  await field(page, "Nome").fill("Do zero");
  await field(page, "Porções").fill("2");
  await field(page, "Minutos de preparo").fill("25");
  await field(page, "Fácil").check();
  await button(page, "Criar rascunho").click();
  await expect(
    page.getByText("Responda se a receita leva álcool"),
  ).toBeVisible();
  await field(page, "Sim").check();
  await button(page, "Criar rascunho").click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("Do zero");
  await expect(page.getByText("Nunca publicada.")).toBeVisible();

  // A draft can be incomplete, but it is not published like this.
  await page.getByRole("link", { name: "Ver a prévia para publicar" }).click();
  await expect(
    page.getByText("falta ao menos um ingrediente e um passo"),
  ).toBeVisible();
  await expect(button(page, "Publicar")).toHaveCount(0);
  await page.getByRole("link", { name: "Voltar para a edição" }).click();

  await button(page, "Adicionar ingrediente").click();
  const ingredient = line(page, "Ingrediente 1");
  await expect(ingredient.getByLabel("Nome", { exact: true })).toBeFocused();
  await ingredient.getByLabel("Nome", { exact: true }).fill("sopa criada");
  await ingredient
    .getByRole("button", { name: "Creme da sopa criada" })
    .click();
  await ingredient.getByLabel("Quantidade (opcional)").fill("1.500");
  await button(page, "Adicionar passo").click();
  const step = line(page, "Passo 1");
  await expect(step.getByLabel("O que fazer")).toBeFocused();
  await step.getByLabel("O que fazer").fill("Misture tudo.");
  await step.getByLabel("Timer (opcional)").fill("8:00");
  await button(page, "Salvar rascunho").click();
  const quantity = ingredient.getByLabel("Quantidade (opcional)");
  await expect(quantity).toBeFocused();
  await expect(quantity).toHaveAccessibleDescription(/sem ponto de milhar/);
  await quantity.fill("1,5");
  await ingredient.getByLabel("Unidade (opcional)").selectOption("xícara");
  await ingredient.getByLabel("Detalhe (opcional)").fill("fresco");
  await button(page, "Salvar rascunho").click();
  await expect(page.getByText("O site ainda não mudou")).toBeFocused();
  await expect(quantity).toHaveValue("1,5");

  await page.getByRole("link", { name: "Ver a prévia para publicar" }).click();
  const shown = [
    "1½ xícara",
    "Creme da sopa criada, fresco",
    "Contém álcool",
    "leite",
    "Timer: 8 min",
  ];
  for (const text of shown) await expect(page.getByText(text)).toBeVisible();
  await button(page, "Publicar").click();
  await page
    .getByRole("dialog")
    .getByRole("button", { name: "Publicar" })
    .click();
  await expect(
    page.getByText("Publicada, sem mudanças pendentes."),
  ).toBeVisible();

  await page.getByRole("link", { name: "Ver no site" }).click();
  await expect(page).toHaveURL(/\/receitas\/[0-9a-f-]{36}$/);
  for (const text of shown)
    await expect(page.getByText(text).filter({ visible: true })).toBeVisible();
});

test("changes stay out of the site until they are published, or are discarded", async ({
  page,
  browser,
}) => {
  await signInAsAdmin(page, "recipes-change");
  const dishId = await addDish(page, "Sopa Mudada", "sopa-mudada");
  const id = await publishRecipe(page, dishId, "mudada");
  const visitor = await browser.newPage();
  const onSite = async (name: string) => {
    await visitor.goto(`/receitas/${id}`);
    await expect(visitor.getByRole("heading", { level: 1 })).toHaveText(name);
  };

  await page.goto(`/admin/receitas/${id}`);
  await button(page, "Editar").click();
  await expect(page.getByText("Publicada, com mudanças")).toBeFocused();
  await field(page, "Nome").fill("Receita trocada");
  await button(page, "Salvar rascunho").click();
  await expect(page.getByText("O site ainda não mudou")).toBeVisible();
  await onSite("Receita mudada");

  // Nobody forgets it.
  await page.getByRole("link", { name: "Início" }).click();
  await expect(
    page.getByRole("link", { name: "Sopa Mudada: Receita mudada" }),
  ).toContainText("Editada em");
  await page.goto("/admin/receitas?q=sopa+mudada&rascunho=sim");
  await page.getByRole("link", { name: /com mudanças não publicadas/ }).click();

  await publish(page);
  await expect(
    page.getByText("Publicada, sem mudanças pendentes."),
  ).toBeVisible();
  await onSite("Receita trocada");

  await button(page, "Editar").click();
  await field(page, "Nome").fill("Receita descartada");
  await button(page, "Salvar rascunho").click();
  await expect(page.getByText("O site ainda não mudou")).toBeVisible();
  await button(page, "Descartar rascunho").click();
  await button(page, "Descartar").click();
  await expect(
    page.getByText("Publicada, sem mudanças pendentes."),
  ).toBeFocused();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Receita trocada",
  );
  await onSite("Receita trocada");
  await visitor.close();
});

test("an old preview does not publish what the person did not see", async ({
  page,
  context,
}) => {
  await signInAsAdmin(page, "recipes-preview");
  const dishId = await addDish(page, "Sopa Revista", "sopa-revista");
  const id = await publishRecipe(page, dishId, "revista");
  await add(page, `recipes/${id}/draft`, {});
  await page.goto(`/admin/receitas/${id}/previa`);
  await expect(button(page, "Publicar")).toBeVisible();

  const other = await context.newPage();
  await other.goto(`/admin/receitas/${id}`);
  await field(other, "Nome").fill("Mudada por outra pessoa");
  await button(other, "Salvar rascunho").click();
  await expect(other.getByText("O site ainda não mudou")).toBeVisible();

  const release = await holdRefresh(page);
  await button(page, "Publicar").click();
  await page
    .getByRole("dialog")
    .getByRole("button", { name: "Publicar" })
    .click();
  await expect(
    page.getByText("O rascunho mudou depois desta prévia"),
  ).toBeVisible();
  // The question is about the old preview, so it does not stay for the new one.
  await button(page, "Publicar").click();
  await expect(page.getByRole("dialog")).toBeVisible();
  release();
  await expect(page.getByRole("dialog")).toHaveCount(0);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Mudada por outra pessoa",
  );
  await other.goto(`/receitas/${id}`);
  await expect(other.getByRole("heading", { level: 1 })).toHaveText(
    "Receita revista",
  );
});

test("lines keep what was typed when they move, with the keyboard", async ({
  page,
}) => {
  await signInAsAdmin(page, "recipes-lines");
  await page.goto("/admin/receitas/nova");
  const texts = page.getByLabel("O que fazer").filter({ visible: true });
  for (const text of ["Primeiro", "Segundo", "Terceiro"]) {
    await button(page, "Adicionar passo").click();
    await texts.last().fill(text);
  }
  const order = () =>
    texts.evaluateAll((fields) =>
      fields.map((item) => (item as HTMLTextAreaElement).value),
    );

  await button(page, "Descer passo 1").press("Enter");
  await expect.poll(order).toEqual(["Segundo", "Primeiro", "Terceiro"]);
  // The focus goes along with the line, so it can go on.
  await expect(button(page, "Descer passo 2")).toBeFocused();
  await page.keyboard.press("Enter");
  await expect.poll(order).toEqual(["Segundo", "Terceiro", "Primeiro"]);
  await expect(button(page, "Descer passo 3")).toBeFocused();
  await expect(page.getByText("Passo 2 agora é o 3.")).toBeAttached();

  // The error is in the empty line, and goes away when the places change.
  await texts.nth(1).fill("");
  await button(page, "Criar rascunho").click();
  await expect(texts.nth(1)).toHaveAccessibleDescription(/Escreva o passo/);
  await button(page, "Remover passo 2").click();
  await expect.poll(order).toEqual(["Segundo", "Primeiro"]);
  await expect(button(page, "Adicionar passo")).toBeFocused();
  await expect(page.getByText("Escreva o passo")).toHaveCount(0);
});

test("a recipe leaves the site when archived, and a new draft ends when discarded", async ({
  page,
}) => {
  await signInAsAdmin(page, "recipes-end");
  const dishId = await addDish(page, "Sopa Arquivada", "sopa-arquivada");
  const id = await publishRecipe(page, dishId, "arquivada");
  await page.goto(`/admin/receitas/${id}`);
  await button(page, "Arquivar receita").click();
  await button(page, "Arquivar").click();
  await expect(page.getByText("Arquivada.", { exact: true })).toBeFocused();
  await expect(button(page, "Editar")).toHaveCount(0);
  await page.goto(`/receitas/${id}`);
  await expect(page.getByText("Não encontrado").first()).toBeVisible();

  // Without a scene, it warns before publishing.
  const lonely = await add(
    page,
    "dishes",
    dish("Sopa sem Cena", "sopa-sem-cena"),
  );
  const draft = await add(page, "recipes", {
    dishId: lonely.id,
    name: "Só um rascunho",
    description: null,
    servings: 1,
    minutes: 1,
    difficulty: "Easy",
    containsAlcohol: false,
    ingredients: [],
    steps: [],
  });
  await page.goto(`/admin/receitas/${draft.id}`);
  await expect(page.getByText("O prato ainda não tem cena")).toBeVisible();
  await button(page, "Descartar rascunho").click();
  await expect(page.getByRole("dialog")).toContainText("deixa de existir");
  await button(page, "Descartar").click();
  await expect(page).toHaveURL(/\/admin\/receitas$/);
  await page.goto(`/admin/receitas/${draft.id}`);
  await expect(page.getByText("Não encontrado").first()).toBeVisible();
});

test("a refused archiving is explained when the page changes", async ({
  page,
}) => {
  await signInAsAdmin(page, "recipes-refused");
  const dishId = await addDish(page, "Sopa Recusada", "sopa-recusada");
  const id = await publishRecipe(page, dishId, "recusada");
  await page.goto(`/admin/receitas/${id}`);
  await button(page, "Arquivar receita").click();
  // Someone else starts to edit it.
  await add(page, `recipes/${id}/draft`, {});
  await button(page, "Arquivar").click();

  await expect(button(page, "Descartar rascunho")).toBeVisible();
  const explanation = page.getByText("publique ou descarte antes");
  await expect(explanation).toBeVisible();
  await button(page, "Descartar rascunho").click();
  await button(page, "Descartar").click();
  await expect(button(page, "Arquivar receita")).toBeVisible();
  await expect(explanation).toHaveCount(0);
});

test("an error that arrives after leaving is not there on the way back", async ({
  page,
}) => {
  await signInAsAdmin(page, "recipes-left");
  const dishId = await addDish(page, "Sopa Deixada", "sopa-deixada");
  const id = await publishRecipe(page, dishId, "deixada");
  await page.goto(`/admin/receitas/${id}`);
  let fail = () => {};
  const left = new Promise<void>((resolve) => (fail = resolve));
  await page.route(`**/api/v1/admin/recipes/${id}/draft`, async (route) => {
    await left;
    await route.abort();
  });
  const failed = page.waitForEvent("requestfailed", (request) =>
    request.url().endsWith(`${id}/draft`),
  );

  await button(page, "Editar").click();
  await page.getByRole("link", { name: "Início" }).click();
  await expect(page).toHaveURL(/\/admin$/);
  fail();
  await failed;
  await page.goBack();
  await expect(button(page, "Editar")).toBeEnabled();
  await expect(page.getByText("O Cozinema não respondeu agora")).toHaveCount(0);
});

test("dishes with the same name are told apart", async ({ page }) => {
  await signInAsAdmin(page, "recipes-same");
  for (const slug of ["sopa-igual", "sopa-igual-2"])
    await add(page, "dishes", dish("Sopa Igual", slug));
  await page.goto("/admin/receitas/nova");
  await field(page, "Prato").fill("sopa igual");
  await page
    .getByRole("button", { name: "Sopa Igual sopa-igual-2, fora do site" })
    .click();
  await expect(line(page, "Prato")).toContainText("sopa-igual-2");
});
