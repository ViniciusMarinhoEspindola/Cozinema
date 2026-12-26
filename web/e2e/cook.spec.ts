import { expect, type Page, test } from "@playwright/test";
import { expectStep, openRecipe, startCooking, tabTo } from "./helpers";

const next = (page: Page) => page.getByRole("button", { name: "Próximo" });
const timer = (page: Page) =>
  page.getByRole("region", { name: "Timer deste passo" });
const otherTimers = (page: Page) =>
  page.getByRole("list", { name: "Timers de outros passos" });

test("timers go on in other steps, after a reload and with the page closed", async ({
  page,
}) => {
  // Steps 1 and 2 have timers of 13 and 10 minutes.
  await page.clock.install();
  await openRecipe(page, "onigiri", "Recheado de atum");
  await page.getByRole("button", { name: "Mais porções" }).click();
  await startCooking(page);

  await timer(page).getByRole("button", { name: "Iniciar timer" }).click();
  await next(page).click();
  await expectStep(page, 2);
  await timer(page).getByRole("button", { name: "Iniciar timer" }).click();
  await page.clock.fastForward("05:00");
  await expect(timer(page)).toContainText(/0[45]:\d\d/);
  await expect(otherTimers(page)).toContainText(/Passo 1: 0[78]:\d\d/);

  await page.reload();
  await expectStep(page, 2);
  await expect(page.getByText("Continuando de onde você parou.")).toBeVisible();
  await expect(page.getByText("Você ajustou para 4 porções.")).toBeVisible();
  await expect(timer(page)).toContainText(/0[45]:\d\d/);

  await page.clock.fastForward("05:00");
  await expect(timer(page)).toContainText("Tempo encerrado");
  await expect(
    page.getByRole("alert").filter({ hasText: "Terminou o timer" }),
  ).toHaveText("Terminou o timer do passo 2.");
  await timer(page).getByRole("button", { name: "Parar aviso" }).click();
  await expect(otherTimers(page)).toContainText(/Passo 1: 0[23]:\d\d/);

  // The other timer ends while the recipe is on the screen instead of cook mode.
  await page.getByRole("link", { name: "Sair" }).click();
  await page.getByRole("button", { name: "Sair mesmo assim" }).click();
  const resume = page.getByRole("link", { name: "Continuar do passo 2" });
  await expect(resume).toBeVisible();
  await page.clock.fastForward("10:00");
  await resume.click();
  await expect(otherTimers(page)).toContainText(/Passo 1: terminou há \d min/);
});

test("a whole recipe with the keyboard only", async ({ page }) => {
  await page.goto("/pratos/sanduiche-com-pao-no-molho");
  await tabTo(page, page.getByRole("link", { name: "Sobras de Natal" }));
  await page.keyboard.press("Enter");
  await tabTo(page, page.getByRole("link", { name: "Começar a cozinhar" }));
  await page.keyboard.press("Enter");

  const heading = page.getByRole("heading", { level: 1 });
  for (let step = 1; step < 4; step++) {
    await expectStep(page, step);
    if (step > 1) await expect(heading).toBeFocused();
    await tabTo(page, next(page));
    await page.keyboard.press("Enter");
  }
  await expectStep(page, 4);
  await expect(heading).toBeFocused();

  await tabTo(page, page.getByRole("button", { name: "Iniciar timer" }));
  await page.keyboard.press("Enter");
  // The same button, now with another action, keeps the focus.
  await expect(page.getByRole("button", { name: "Pausar" })).toBeFocused();

  const finish = page.getByRole("button", { name: "Terminei" });
  await tabTo(page, finish);
  await page.keyboard.press("Enter");
  const dialog = page.getByRole("dialog", {
    name: "Terminar com timer ligado?",
  });
  await expect(dialog).toBeVisible();
  await page.keyboard.press("Escape");
  await expect(dialog).toBeHidden();
  await expect(finish).toBeFocused();

  await page.keyboard.press("Enter");
  await tabTo(
    page,
    dialog.getByRole("button", { name: "Terminar mesmo assim" }),
  );
  await page.keyboard.press("Enter");
  await expect(heading).toHaveText("Prato pronto!");
  await expect(heading).toBeFocused();
});

test.describe("screen", () => {
  const warning = "Este navegador pode apagar a tela.";

  /** The real lock depends on the machine. This one counts the requests and can refuse them. */
  async function fakeWakeLock(page: Page, refuse: boolean) {
    await page.addInitScript((refuse) => {
      const state = { requests: 0, locks: [] as { released: boolean }[] };
      Object.assign(window, { wakeLockState: state });
      Object.defineProperty(navigator, "wakeLock", {
        value: {
          async request() {
            state.requests++;
            if (refuse) throw new DOMException("Refused", "NotAllowedError");
            const lock = {
              released: false,
              async release() {
                lock.released = true;
              },
            };
            state.locks.push(lock);
            return lock;
          },
        },
      });
    }, refuse);
  }

  /** Requests made and locks still active. */
  const readLocks = (page: Page) =>
    page.evaluate(() => {
      const { wakeLockState: state } = window as unknown as {
        wakeLockState: { requests: number; locks: { released: boolean }[] };
      };
      return [
        state.requests,
        state.locks.filter((lock) => !lock.released).length,
      ];
    });

  test("stays on, also after coming back to the page", async ({ page }) => {
    await fakeWakeLock(page, false);
    await openRecipe(page, "onigiri", "Recheado de atum");
    await startCooking(page);
    await expect.poll(() => readLocks(page)).toEqual([1, 1]);

    // Browsers drop the lock when the page is hidden.
    await page.evaluate(() => {
      const { wakeLockState: state } = window as unknown as {
        wakeLockState: { locks: { released: boolean }[] };
      };
      state.locks.forEach((lock) => (lock.released = true));
      const show = (value: string) => {
        Object.defineProperty(document, "visibilityState", {
          value,
          configurable: true,
        });
        document.dispatchEvent(new Event("visibilitychange"));
      };
      show("hidden");
      show("visible");
    });
    await expect.poll(() => readLocks(page)).toEqual([2, 1]);
    await expect(page.getByText(warning)).toBeHidden();

    await page.getByRole("link", { name: "Sair" }).click();
    await expect(
      page.getByRole("heading", { name: "Ingredientes" }),
    ).toBeVisible();
    await expect.poll(() => readLocks(page)).toEqual([2, 0]);
  });

  test("a refusal shows a warning, and the rest works", async ({ page }) => {
    await fakeWakeLock(page, true);
    await openRecipe(page, "onigiri", "Recheado de atum");
    await startCooking(page);
    await expect(page.getByText(warning)).toBeVisible();
    await next(page).click();
    await expectStep(page, 2);
  });
});
