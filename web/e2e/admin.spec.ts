import { expect, type Page, test } from "@playwright/test";
import { field, signIn, signInAsAdmin, tabTo } from "./helpers";

// Each test creates its own items: they run at the same time in the same catalog.

const sections = ["/admin", "/admin/obras", "/admin/ingredientes/novo"];

/** For what the test only needs to exist. */
async function add(page: Page, path: string, body: object) {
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
  return answer.item as { id: string };
}

const title = (name: string, slug: string, type = "Movie") => ({
  name,
  slug,
  type,
  originalName: null,
  isAnime: false,
  year: null,
});

test("a visitor signs in and comes back, and a member has no access", async ({
  page,
}) => {
  await page.goto("/admin/pratos");
  await expect(page).toHaveURL(/\/entrar\?de=%2Fadmin%2Fpratos$/);

  await signIn(page, "admin-member");
  for (const section of sections) {
    await page.goto(section);
    await expect(page.getByText("Sem acesso")).toBeVisible();
    await expect(page.getByRole("button", { name: "Criar" })).toHaveCount(0);
  }
  await page.goto("/conta");
  await expect(page.getByText("admin-member@example.com")).toBeVisible();
  await expect(page.getByText("Administrar o catálogo")).toHaveCount(0);
});

test("creates a series, with the error next to the field", async ({ page }) => {
  await signInAsAdmin(page, "admin-titles");
  await page.goto("/conta");
  await page.getByRole("link", { name: "Administrar o catálogo" }).click();
  await page
    .getByRole("navigation", { name: "Administração" })
    .getByRole("link", { name: "Obras" })
    .click();
  await page.getByRole("link", { name: "Nova obra" }).click();

  const name = field(page, "Nome");
  await page.getByRole("button", { name: "Criar obra" }).click();
  await expect(name).toBeFocused();
  await expect(name).toHaveAccessibleDescription(/Preencha o nome/);

  await name.fill("Série de Teste à Noite");
  await field(page, "Série").check();
  await expect(field(page, "Endereço")).toHaveValue("serie-de-teste-a-noite");
  const year = field(page, "Ano (opcional)");
  await year.fill("1700");
  await page.getByRole("button", { name: "Criar obra" }).click();
  await expect(year).toBeFocused();
  await expect(year).toHaveAccessibleDescription(/a partir de 1888/);
  await year.fill("1994");
  await page.getByRole("button", { name: "Criar obra" }).click();
  await expect(page).toHaveURL(/\/admin\/obras\/[0-9a-f-]{36}$/);
  await expect(year).toHaveValue("1994");

  await page.goto("/admin/obras?q=teste+a+noite");
  await expect(
    page.getByRole("link", { name: "Série de Teste à Noite" }),
  ).toContainText("Série, 1994");
});

test("adds and deletes episodes, and a title with one stays", async ({
  page,
}) => {
  await signInAsAdmin(page, "admin-episodes");
  const { id } = await add(
    page,
    "titles",
    title("Série com Episódios", "serie-com-episodios", "Series"),
  );
  await page.goto(`/admin/obras/${id}`);
  await page.getByText("Adicionar episódio").click();
  const adding = page.locator("details", { hasText: "Adicionar episódio" });
  await adding.getByLabel("Temporada").fill("2");
  await adding.getByLabel("Episódio").fill("3");
  await adding.getByRole("button", { name: "Adicionar" }).click();
  await expect(page.getByText("Episódio adicionado.")).toBeFocused();
  await expect(adding.getByLabel("Temporada")).toHaveValue("");

  await adding.getByLabel("Temporada").fill("2");
  await adding.getByLabel("Episódio").fill("3");
  await adding.getByRole("button", { name: "Adicionar" }).click();
  await expect(adding.getByLabel("Episódio")).toHaveAccessibleDescription(
    /já tem este episódio/,
  );
  await adding.getByLabel("Episódio").fill("4");
  await adding.getByRole("button", { name: "Adicionar" }).click();
  await expect(page.getByText("T2 E4")).toBeVisible();

  await page.getByRole("button", { name: "Apagar obra" }).click();
  await page.getByRole("button", { name: "Apagar", exact: true }).click();
  await expect(page.getByText("a obra tem episódios ou cenas")).toBeVisible();

  await page.getByText("T2 E3").click();
  await page.getByRole("button", { name: "Apagar T2 E3" }).click();
  await page.getByRole("button", { name: "Apagar", exact: true }).click();
  await expect(page.getByText("T2 E3")).toHaveCount(0);
});

test("an ingredient needs an answer about the allergens", async ({ page }) => {
  await signInAsAdmin(page, "admin-ingredients");
  await page.goto("/admin/ingredientes/novo");
  await field(page, "Nome").fill("Molho de teste");
  await field(page, "soja").check();
  const create = page.getByRole("button", { name: "Criar ingrediente" });
  await create.click();
  await expect(
    page.getByText("Responda se a lista foi conferida."),
  ).toBeVisible();

  await field(page, "Não, pode haver outros").check();
  await create.click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Molho de teste",
  );
  await expect(field(page, "soja")).toBeChecked();

  await field(page, "Sim, foi conferida").check();
  await page.getByRole("button", { name: "Salvar" }).click();
  await expect(page.getByText("Salvo.")).toBeFocused();
  await page.reload();
  await expect(field(page, "Sim, foi conferida")).toBeChecked();
});

test("a name is not repeated, and the form starts empty after creating", async ({
  page,
}) => {
  await signInAsAdmin(page, "admin-repeated");
  await add(page, "ingredients", {
    name: "Tempero repetido",
    allergens: [],
    allergensReviewed: true,
  });
  await page.goto("/admin/ingredientes");
  const create = page.getByRole("button", { name: "Criar ingrediente" });
  await page.getByRole("link", { name: "Novo ingrediente" }).click();
  await field(page, "Nome").fill("Tempero repetido");
  await field(page, "Sim, foi conferida").check();
  await create.click();
  await expect(
    page.getByText("Já existe um ingrediente com este nome."),
  ).toBeVisible();
  await field(page, "Nome").fill("Outro tempero repetido");
  await create.click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Outro tempero repetido",
  );

  await page.getByRole("button", { name: "Apagar ingrediente" }).click();
  await page.getByRole("button", { name: "Apagar", exact: true }).click();
  await expect(page).toHaveURL(/\/admin\/ingredientes$/);
  await field(page, "Buscar por nome").fill("tempero repetido");
  await field(page, "Buscar por nome").press("Enter");
  await expect(
    page.getByRole("link", { name: /tempero repetido/i }),
  ).toHaveCount(1);
  await page.getByRole("link", { name: "Novo ingrediente" }).click();
  await expect(field(page, "Nome")).toHaveValue("");
});

test("creates a dish with a scene and verifies its time", async ({ page }) => {
  await signInAsAdmin(page, "admin-dishes");
  const { id } = await add(
    page,
    "titles",
    title("Cena de Teste", "cena-de-teste", "Series"),
  );
  await add(page, `titles/${id}/episodes`, { season: 1, number: 7 });

  await page.goto("/admin/pratos/novo");
  await field(page, "Nome").fill("Prato de Teste");
  await field(page, "Comida").check();
  await page.getByRole("button", { name: "Criar prato" }).click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Prato de Teste",
  );
  await expect(page.getByText("fica fora do site")).toBeVisible();
  await page.getByText("Adicionar cena").click();
  const save = page.getByRole("button", { name: "Adicionar", exact: true });
  await save.click();
  const search = field(page, "Obra");
  await expect(search).toBeFocused();
  await expect(search).toHaveAccessibleDescription(/escolha a obra/);

  await search.fill("cena de tes");
  await page.getByRole("button", { name: "Cena de Teste" }).click();
  await expect(
    page.getByRole("button", { name: "Trocar obra: Cena de Teste" }),
  ).toBeFocused();
  await field(page, "Episódio").selectOption("T1 E7");
  const time = field(page, "Minuto em que começa (opcional)");
  await time.fill("62");
  await save.click();
  await expect(time).toBeFocused();
  await expect(time).toHaveAccessibleDescription(/como 62:30/);
  await time.fill("62:30");
  await save.click();
  await expect(page.getByText("Cena adicionada.")).toBeVisible();

  await page.getByText("Cena de Teste, T1 E7").click();
  const scene = page.locator("details", { hasText: "Cena de Teste, T1 E7" });
  await expect(scene.getByText("preencha e salve o minuto")).toBeVisible();
  await expect(scene.getByLabel("Episódio")).toHaveValue(/.{36}/);
  await scene.getByLabel("Versão do vídeo (opcional)").fill("Blu-ray");
  await scene.getByRole("button", { name: "Salvar cena" }).click();
  await scene
    .getByRole("button", { name: "Conferir o minuto 1:02:30" })
    .click();
  await page.getByRole("button", { name: "Sim, conferi no vídeo" }).click();
  await expect(scene.getByText(/1:02:30, conferido em/)).toBeVisible();

  await scene.getByLabel("Minuto em que começa (opcional)").fill("1:02:31");
  await scene.getByRole("button", { name: "Salvar cena" }).click();
  await expect(scene.getByText("1:02:31, falta conferir")).toBeVisible();
});

test("what is on the site keeps its address and its only scene", async ({
  page,
}) => {
  await signInAsAdmin(page, "admin-visible");
  await page.goto("/admin/pratos?q=onigiri");
  await page.getByRole("link", { name: /onigiri/i }).click();

  await expect(field(page, "Endereço")).not.toBeEditable();
  await expect(page.getByRole("link", { name: "Ver no site" })).toHaveAttribute(
    "href",
    "/pratos/onigiri",
  );
  await page.locator("section details").first().click();
  await page.getByRole("button", { name: "Apagar cena" }).click();
  await page.getByRole("button", { name: "Apagar", exact: true }).click();
  await expect(page.getByText("é a única cena")).toBeVisible();
});

test("leaving with changes asks first, and discarding them is for real", async ({
  page,
}) => {
  await signInAsAdmin(page, "admin-unsaved");
  const { id } = await add(
    page,
    "titles",
    title("Obra Não Salva", "obra-nao-salva"),
  );
  await page.goto(`/admin/obras/${id}`);
  const name = field(page, "Nome");
  await name.fill("Outro nome");

  await page.getByRole("link", { name: "Pratos" }).click();
  await expect(page.getByRole("dialog")).toContainText("Sair sem salvar?");
  await page.getByRole("button", { name: "Continuar editando" }).click();
  await expect(name).toHaveValue("Outro nome");

  await page.getByRole("link", { name: "Obras" }).click();
  await page.getByRole("button", { name: "Sair sem salvar" }).click();
  await expect(page).toHaveURL(/\/admin\/obras$/);
  await page.getByRole("link", { name: "Obra Não Salva" }).click();
  await expect(name).toHaveValue("Obra Não Salva");

  // Saved: nothing to ask.
  await name.fill("Obra Salva");
  await page.getByRole("button", { name: "Salvar" }).click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Obra Salva",
  );
  await page.getByRole("link", { name: "Pratos" }).click();
  await expect(page).toHaveURL(/\/admin\/pratos$/);

  // The buttons of the browser do not ask, because nothing is lost.
  await page.goBack();
  await name.fill("Ainda digitando");
  await page.goForward();
  await expect(name).toHaveCount(0);
  await page.goBack();
  await expect(name).toHaveValue("Ainda digitando");
});

test("when someone else saved first, nothing typed is lost", async ({
  page,
  context,
}) => {
  await signInAsAdmin(page, "admin-conflict");
  const { id } = await add(
    page,
    "titles",
    title("Obra em Conflito", "obra-em-conflito"),
  );
  await page.goto(`/admin/obras/${id}`);
  const other = await context.newPage();
  await other.goto(page.url());
  await field(other, "Nome original (opcional)").fill("From the other");
  await other.getByRole("button", { name: "Salvar" }).click();
  await expect(other.getByText("Salvo.")).toBeVisible();

  const original = field(page, "Nome original (opcional)");
  await original.fill("Mine");
  await page.getByRole("button", { name: "Salvar" }).click();
  await expect(page.getByText("Outra pessoa mudou este item")).toBeFocused();
  await expect(original).toHaveValue("Mine");
  await page.getByRole("button", { name: "Recarregar" }).click();
  await expect(original).toHaveValue("From the other");
  await original.fill("Mine");
  await page.getByRole("button", { name: "Salvar" }).click();
  await expect(page.getByText("Salvo.")).toBeVisible();
});

test("without an answer or with too much content, what was typed stays", async ({
  page,
}) => {
  await signInAsAdmin(page, "admin-failures");
  await page.goto("/admin/obras/nova");
  const name = field(page, "Nome");
  await name.fill("Obra sem Resposta");
  await field(page, "Filme").check();
  await page.route("**/api/v1/admin/titles", (route) =>
    route.fulfill({ status: 503 }),
  );
  await page.getByRole("button", { name: "Criar obra" }).click();
  await expect(page.getByText("O Cozinema não respondeu agora")).toBeFocused();
  await expect(name).toHaveValue("Obra sem Resposta");
  await page.unroute("**/api/v1/admin/titles");

  // Through the address of the site, and not straight to the API.
  const answer = await page.evaluate(async () => {
    const response = await fetch("/api/v1/admin/titles", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ name: "a".repeat(600 * 1024) }),
    });
    return [response.status, (await response.json()).code];
  });
  expect(answer).toEqual([413, "payload_too_large"]);
});

test("works only with the keyboard", async ({ page }) => {
  await signInAsAdmin(page, "admin-keyboard");
  await page.goto("/admin/obras/nova");
  await tabTo(page, field(page, "Nome"));
  await page.keyboard.type("Obra do Teclado");
  await tabTo(page, field(page, "Filme"));
  await page.keyboard.press("Space");
  await tabTo(page, page.getByRole("button", { name: "Criar obra" }));
  await page.keyboard.press("Enter");
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Obra do Teclado",
  );
});
