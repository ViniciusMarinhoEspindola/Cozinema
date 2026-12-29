import { expect, test } from "@playwright/test";
import {
  add,
  dish,
  expectAccessible,
  openRecipe,
  publishRecipe,
  scene,
  signIn,
  signInAsAdmin,
  startCooking,
  title,
} from "./helpers";

for (const colorScheme of ["light", "dark"] as const) {
  test.describe(`${colorScheme} theme`, () => {
    // Without the animations, axe does not measure a color in the middle of a change.
    test.use({ colorScheme, contextOptions: { reducedMotion: "reduce" } });

    for (const [address, content] of [
      ["/", "Prato do dia"],
      ["/busca?q=lamen", "Lámen com presunto"],
      ["/busca?q=nada-com-este-nome", "Ver todos"],
      ["/obras/food-wars", "Food Wars!"],
      ["/pratos/nao-existe", "Não encontrado"],
      ["/entrar?erro=falhou", "Não foi possível entrar"],
    ] as const) {
      test(address, async ({ page }) => {
        await page.goto(address);
        await expect(page.getByText(content).first()).toBeVisible();
        await expectAccessible(page);
      });
    }

    test("dish with the scene open, and recipe with other servings", async ({
      page,
    }) => {
      await page.goto("/pratos/white-russian");
      await page.getByText("Mostrar a cena").click();
      await expectAccessible(page);

      await page.getByRole("link", { name: "Inspirada no filme" }).click();
      await page.getByRole("button", { name: "Mais porções" }).click();
      await expect(page.getByRole("status")).toHaveText("2 porções");
      await expectAccessible(page);
    });

    test("account and the confirmation to delete it", async ({ page }) => {
      await signIn(page, `axe-${colorScheme}`);
      await page.goto("/conta");
      await expect(page.getByText("@example.com")).toBeVisible();
      await expectAccessible(page);

      await page.getByRole("button", { name: "Excluir minha conta" }).click();
      await expect(page.getByRole("dialog")).toBeVisible();
      await expectAccessible(page);
    });

    test("administration pages", async ({ page }) => {
      test.slow();
      await signInAsAdmin(page, `axe-pages-${colorScheme}`);
      for (const [address, content] of [
        ["/admin", "Pratos, as cenas"],
        ["/admin/obras", "Nova obra"],
        ["/admin/receitas?rascunho=sim", "Nova receita"],
        ["/admin/ingredientes", "Novo ingrediente"],
        ["/admin/obras/nova", "Criar obra"],
        ["/admin/pratos/novo", "Criar prato"],
        ["/admin/pratos?q=nada-com-este-nome", "Nada encontrado"],
        ["/admin/obras/00000000-0000-0000-0000-000000000000", "Não encontrado"],
      ] as const) {
        await page.goto(address);
        await expect(page.getByText(content).first()).toBeVisible();
        await expectAccessible(page);
      }
    });

    test("administration forms, with errors and dialogs", async ({ page }) => {
      await signInAsAdmin(page, `axe-forms-${colorScheme}`);
      await page.goto("/admin/ingredientes/novo");
      await page.getByRole("button", { name: "Criar ingrediente" }).click();
      await expect(page.getByText("Preencha o nome")).toBeVisible();
      await expectAccessible(page);

      await page.goto("/admin/receitas/nova");
      await page.getByRole("button", { name: "Adicionar ingrediente" }).click();
      await page.getByRole("button", { name: "Adicionar passo" }).click();
      await page.getByRole("button", { name: "Criar rascunho" }).click();
      await expect(page.getByText("Busque e escolha o prato")).toBeVisible();
      await expectAccessible(page);

      await page.goto("/admin/pratos?q=onigiri");
      await page.getByRole("link", { name: /onigiri/i }).click();
      await page.locator("section details").first().click();
      await page.getByText("Adicionar cena").click();
      await page.getByLabel("Obra", { exact: true }).fill("a");
      await expect(page.getByText(/encontrados?\.|Mostrando/)).toBeVisible();
      await expectAccessible(page);

      await page.getByRole("button", { name: "Apagar prato" }).click();
      await expect(page.getByRole("dialog")).toBeVisible();
      await expectAccessible(page);
    });

    test("administration items, from the title to the recipe", async ({
      page,
    }) => {
      test.slow();
      const name = `axe-items-${colorScheme}`;
      await signInAsAdmin(page, name);
      const series = await add(
        page,
        "titles",
        title(`Série ${name}`, `serie-${name}`, "Series"),
      );
      await add(page, `titles/${series.id}/episodes`, { season: 1, number: 1 });
      const { id: dishId } = await add(
        page,
        "dishes",
        dish(`Sopa ${name}`, `sopa-${name}`),
      );
      await add(
        page,
        `dishes/${dishId}/appearances`,
        scene(series.id, { startsAtSeconds: 60, mediaVersion: "Blu-ray" }),
      );
      const recipeId = await publishRecipe(page, dishId, name);

      await page.goto(`/admin/obras/${series.id}`);
      await page.getByText("T1 E1").click();
      await page.getByText("Adicionar episódio").click();
      await page
        .getByRole("button", { name: "Adicionar", exact: true })
        .click();
      await expect(
        page.getByText("Use um número a partir de 1.").first(),
      ).toBeVisible();
      await expectAccessible(page);

      await page.goto("/admin/ingredientes?q=axe-items");
      await page.getByRole("link", { name: `Ingrediente ${name}` }).click();
      await page.getByRole("button", { name: "Salvar" }).click();
      await expect(page.getByText("Salvo.", { exact: true })).toBeVisible();
      await expectAccessible(page);

      await page.goto(`/admin/pratos/${dishId}`);
      await page.getByText("falta conferir").click();
      await page
        .getByRole("button", { name: "Conferir o minuto 1:00" })
        .click();
      await expect(page.getByRole("dialog")).toBeVisible();
      await expectAccessible(page);

      await page.goto(`/admin/receitas/${recipeId}`);
      await expect(
        page.getByRole("button", { name: "Arquivar receita" }),
      ).toBeVisible();
      await expectAccessible(page);
      await page.getByRole("button", { name: "Editar" }).click();
      await page.getByLabel("Quantidade (opcional)").fill("1.500");
      await page.getByRole("button", { name: "Salvar rascunho" }).click();
      await expect(page.getByText("sem ponto de milhar")).toBeVisible();
      await expectAccessible(page);

      await page.goto(`/admin/receitas/${recipeId}/previa`);
      const publish = page.getByRole("button", { name: "Publicar" });
      await expect(publish).toBeVisible();
      await expectAccessible(page);
      await publish.click();
      await expect(page.getByRole("dialog")).toBeVisible();
      await expectAccessible(page);
    });

    test("cook mode, with timers and the confirmation", async ({ page }) => {
      await page.clock.install();
      await openRecipe(page, "onigiri", "Recheado de atum");
      await startCooking(page);
      await expectAccessible(page);

      await page.getByRole("button", { name: "Iniciar timer" }).click();
      await page.getByRole("button", { name: "Próximo" }).click();
      await page.getByRole("button", { name: "Iniciar timer" }).click();
      await expectAccessible(page);

      await page.getByRole("link", { name: "Sair" }).click();
      await expect(page.getByRole("dialog")).toBeVisible();
      await expectAccessible(page);
      await page.getByRole("button", { name: "Continuar cozinhando" }).click();

      await page.clock.fastForward("15:00");
      await expect(page.getByText("Tempo encerrado")).toBeVisible();
      await expect(
        page.getByRole("button", { name: "Parar aviso do passo 1" }),
      ).toBeVisible();
      await expectAccessible(page);
    });
  });
}
