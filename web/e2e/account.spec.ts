import { readFile } from "node:fs/promises";
import { expect, test } from "@playwright/test";
import { acceptAtGoogle, signIn } from "./helpers";

const signInLink = { name: "Entrar", exact: true };
const accountLink = { name: "Conta", exact: true };

test("signs in from a dish, sees the account, downloads the data and signs out", async ({
  page,
}) => {
  await page.goto("/pratos/onigiri");
  await page.getByRole("link", signInLink).click();
  await page.getByRole("link", { name: "Continuar com o Google" }).click();
  await acceptAtGoogle(page, "ana");

  await expect(page).toHaveURL(/\/pratos\/onigiri$/);
  await page.getByRole("link", accountLink).click();
  await expect(page.getByText("ana@example.com")).toBeVisible();

  const downloading = page.waitForEvent("download");
  await page.getByRole("link", { name: "Baixar meus dados" }).click();
  const download = await downloading;
  expect(download.suggestedFilename()).toBe("cozinema-meus-dados.json");
  expect(
    JSON.parse(await readFile(await download.path(), "utf8")),
  ).toMatchObject({
    googleSubject: "fake-ana",
    role: "Member",
  });

  await page.getByRole("button", { name: "Sair" }).click();
  await expect(page).toHaveURL("/");
  await expect(page.getByRole("link", signInLink)).toBeVisible();
  await page.goto("/conta");
  await expect(page).toHaveURL(/\/entrar\?de=%2Fconta$/);
});

test("deletes the account only after the confirmation, in every device", async ({
  page,
  browser,
}) => {
  await signIn(page, "bia");
  const other = await browser.newPage();
  await signIn(other, "bia");

  await page.goto("/conta");
  await page.getByRole("button", { name: "Excluir minha conta" }).click();
  await page.getByRole("button", { name: "Manter a conta" }).click();
  await page.reload();
  await expect(page.getByText("bia@example.com")).toBeVisible();

  await page.getByRole("button", { name: "Excluir minha conta" }).click();
  await page.getByRole("button", { name: "Excluir para sempre" }).click();
  await expect(page).toHaveURL("/");
  await expect(page.getByRole("link", signInLink)).toBeVisible();

  await other.goto("/conta");
  await expect(other).toHaveURL(/\/entrar/);
  await other.close();
});

test("a visitor who opens the account signs in and gets there", async ({
  page,
}) => {
  await page.goto("/conta");
  await page.getByRole("link", { name: "Continuar com o Google" }).click();
  await acceptAtGoogle(page, "caio");

  await expect(page).toHaveURL(/\/conta$/);
  await expect(page.getByText("caio@example.com")).toBeVisible();
});

test("giving up at Google explains what happened and does not sign in", async ({
  page,
}) => {
  await page.goto("/entrar");
  await page.getByRole("link", { name: "Continuar com o Google" }).click();
  await page.getByRole("link", { name: "Refuse" }).click();

  await expect(page).toHaveURL(/\/entrar\?erro=falhou$/);
  await expect(page.getByText("Não foi possível entrar")).toBeVisible();
  await expect(page.getByRole("link", signInLink)).toBeVisible();
});

test("an account that cannot be reached now says so and keeps the session", async ({
  page,
}) => {
  await signIn(page, "davi");
  await page.goto("/conta");
  await page.route("**/api/v1/me", (route) => route.fulfill({ status: 503 }));

  await page.getByRole("button", { name: "Excluir minha conta" }).click();
  await page.getByRole("button", { name: "Excluir para sempre" }).click();

  await expect(
    page.getByText("Não foi possível excluir a conta"),
  ).toBeVisible();
  await expect(page).toHaveURL(/\/conta$/);
});

test("the open site renews the session once, and only for who is signed in", async ({
  page,
}) => {
  const requests: string[] = [];
  page.on("request", (request) => {
    if (request.url().endsWith("/api/v1/me")) requests.push(request.url());
  });
  await page.goto("/pratos/onigiri");
  await expect(page.getByRole("link", signInLink)).toBeVisible();
  expect(requests).toHaveLength(0);

  await signIn(page, "eva");
  await expect.poll(() => requests.length).toBe(1);
  await page.waitForLoadState("networkidle");
  await page.getByRole("link", accountLink).click();
  await expect(page.getByText("eva@example.com")).toBeVisible();
  expect(requests).toHaveLength(1);
});
