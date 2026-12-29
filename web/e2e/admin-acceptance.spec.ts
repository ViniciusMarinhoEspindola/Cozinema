import { readdirSync } from "node:fs";
import { expect, type Page, test } from "@playwright/test";
import { field, signIn, signInAsAdmin } from "./helpers";

/** Read from the folders, so a new screen is here without anyone remembering it. */
const screens = readdirSync("app/admin", { recursive: true, encoding: "utf8" })
  .map((file) => `/admin/${file.replaceAll("\\", "/")}`)
  .filter((file) => file.endsWith("/page.tsx"))
  .map((file) =>
    file
      .replace("/page.tsx", "")
      .replace("[id]", "00000000-0000-7000-8000-000000000000"),
  );

test("a visitor goes to the login in every screen, and comes back", async ({
  page,
}) => {
  test.slow();
  expect(screens).toContain("/admin");
  expect(screens.length).toBeGreaterThanOrEqual(14);
  for (const screen of screens) {
    await page.goto(screen);
    await expect(page).toHaveURL(`/entrar?de=${encodeURIComponent(screen)}`);
  }
});

test("a member has no access to any screen, and search engines neither", async ({
  page,
}) => {
  test.slow();
  await signIn(page, "acceptance-member");
  for (const screen of screens) {
    await page.goto(screen);
    await expect(
      page.getByRole("heading", { level: 1, name: "Sem acesso" }),
    ).toBeVisible();
    await expect(page.locator("main form")).toHaveCount(0);
    await expect(
      page.locator('meta[name="robots"][content*="noindex"]').first(),
    ).toBeAttached();
  }
  await page.goto("/conta");
  await expect(page.getByText("acceptance-member@example.com")).toBeVisible();
  await expect(page.getByText("Administrar o catálogo")).toHaveCount(0);
});

const button = (page: Page, name: string) =>
  page.getByRole("button", { name, exact: true });

async function openNew(page: Page, section: string, link: string) {
  await page
    .getByRole("navigation", { name: "Administração" })
    .getByRole("link", { name: section })
    .click();
  await page.getByRole("link", { name: link }).click();
}

const heading = (page: Page, name: string) =>
  expect(page.getByRole("heading", { level: 1 })).toHaveText(name);

test("a dish goes from nothing to the site, changes and leaves it, only with the screens", async ({
  page,
  browser,
}) => {
  test.slow();
  await signInAsAdmin(page, "acceptance-admin");
  await page.goto("/conta");
  await page.getByRole("link", { name: "Administrar o catálogo" }).click();

  await openNew(page, "Obras", "Nova obra");
  await field(page, "Nome").fill("Série do Caminho Inteiro");
  await field(page, "Série").check();
  await button(page, "Criar obra").click();
  await heading(page, "Série do Caminho Inteiro");
  await page.getByText("Adicionar episódio").click();
  await field(page, "Temporada").fill("2");
  await field(page, "Episódio").fill("5");
  await button(page, "Adicionar").click();
  await expect(page.getByText("T2 E5")).toBeVisible();

  await openNew(page, "Ingredientes", "Novo ingrediente");
  await field(page, "Nome").fill("Leite do caminho inteiro");
  await field(page, "leite").check();
  await field(page, "Sim, foi conferida").check();
  await button(page, "Criar ingrediente").click();
  await heading(page, "Leite do caminho inteiro");

  await openNew(page, "Pratos", "Novo prato");
  await field(page, "Nome").fill("Torta do Caminho Inteiro");
  await field(page, "Comida").check();
  await field(page, "Outras palavras para a busca (opcional)").fill(
    "palavrasecreta",
  );
  await button(page, "Criar prato").click();
  await heading(page, "Torta do Caminho Inteiro");
  await page.getByText("Adicionar cena").click();
  await field(page, "Obra").fill("caminho inteiro");
  await page.getByRole("button", { name: "Série do Caminho Inteiro" }).click();
  await field(page, "Episódio").selectOption("T2 E5");
  await field(page, "Minuto em que começa (opcional)").fill("40:00");
  await field(page, "Versão do vídeo (opcional)").fill("Blu-ray");
  await button(page, "Adicionar").click();
  await expect(page.getByText("Cena adicionada.")).toBeVisible();
  await page.getByText("Série do Caminho Inteiro, T2 E5").click();
  await button(page, "Conferir o minuto 40:00").click();
  await button(page, "Sim, conferi no vídeo").click();
  await expect(page.getByText(/40:00, conferido em/).first()).toBeVisible();

  await openNew(page, "Receitas", "Nova receita");
  await field(page, "Prato").fill("caminho inteiro");
  await page.getByRole("button", { name: "Torta do Caminho Inteiro" }).click();
  await field(page, "Nome").fill("Da casa");
  await field(page, "Porções").fill("4");
  await field(page, "Minutos de preparo").fill("35");
  await field(page, "Fácil").check();
  await field(page, "Não").check();
  await button(page, "Adicionar ingrediente").click();
  const ingredient = page.getByRole("group", { name: "Ingrediente 1" });
  await ingredient.getByLabel("Nome", { exact: true }).fill("caminho inteiro");
  await ingredient
    .getByRole("button", { name: "Leite do caminho inteiro" })
    .click();
  await ingredient.getByLabel("Quantidade (opcional)").fill("300");
  await ingredient.getByLabel("Unidade (opcional)").selectOption("ml");
  await button(page, "Adicionar passo").click();
  // It is only text, there and on the site.
  const step = "Misture <b>tudo</b>.";
  await field(page, "O que fazer").fill(step);
  await button(page, "Criar rascunho").click();
  await heading(page, "Da casa");

  const visitor = await browser.newPage();
  const search = async (text: string) => {
    await visitor.goto(`/busca?q=${encodeURIComponent(text)}`);
    await expect(visitor.getByRole("heading", { level: 1 })).toBeVisible();
    return visitor.getByRole("link", { name: "Torta do Caminho Inteiro" });
  };
  const address = "/pratos/torta-do-caminho-inteiro";
  const expectOffTheSite = async () => {
    await expect(await search("palavrasecreta")).toHaveCount(0);
    await visitor.goto(address);
    await expect(
      visitor.getByRole("heading", { name: "Não encontrado" }),
    ).toBeVisible();
  };
  await expectOffTheSite();

  await page.getByRole("link", { name: "Ver a prévia para publicar" }).click();
  await expect(page.getByText("Prévia: ainda não está no site")).toBeVisible();
  // By role, because the form that was left can still be in the page, hidden, with the same text.
  await expect(
    page.getByRole("listitem").filter({ hasText: step }),
  ).toBeVisible();
  await button(page, "Publicar").click();
  await page
    .getByRole("dialog")
    .getByRole("button", { name: "Publicar" })
    .click();
  await expect(
    page.getByText("Publicada, sem mudanças pendentes."),
  ).toBeVisible();

  // By another word, by the title, and then the whole way to the recipe.
  await expect(await search("palavrasecreta")).toBeVisible();
  await (await search("serie do caminho inteiro")).click();
  await expect(visitor).toHaveURL(address);
  // Next.js keeps the search hidden, with the same texts.
  const shown = (text: string) =>
    visitor.getByText(text).filter({ visible: true }).first();
  await expect(shown("Série, T2 E5")).toBeVisible();
  await expect(visitor.getByText("palavrasecreta")).toHaveCount(0);
  await visitor.getByRole("link", { name: "Da casa" }).click();
  await heading(visitor, "Da casa");
  for (const text of [
    "300 ml",
    "Leite do caminho inteiro",
    step,
    // The time only goes to the site because it was verified.
    "comece a cozinhar aos 5 min",
    "Versão: Blu-ray",
  ])
    await expect(shown(text)).toBeVisible();

  // What is not a recipe changes there as soon as it is saved.
  await page.getByRole("link", { name: "Torta do Caminho Inteiro" }).click();
  await field(page, "Nome").fill("Torta do Fim do Caminho");
  await button(page, "Salvar").click();
  await heading(page, "Torta do Fim do Caminho");
  await visitor.goto(address);
  await heading(visitor, "Torta do Fim do Caminho");

  await openNew(page, "Receitas", "Torta do Fim do Caminho");
  await button(page, "Arquivar receita").click();
  await button(page, "Arquivar").click();
  await expect(page.getByText("Arquivada.", { exact: true })).toBeVisible();
  await expectOffTheSite();
  await visitor.close();
});
