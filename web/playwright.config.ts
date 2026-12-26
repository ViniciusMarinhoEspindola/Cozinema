import { defineConfig, devices } from "@playwright/test";

/** Needs the whole stack running, with the development dishes. See scripts/browser-test.sh. */
export default defineConfig({
  testDir: "e2e",
  outputDir: "test-results",
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  // A test that only passes on the second try has a problem that must be seen.
  retries: 0,
  reporter: "list",
  use: {
    ...devices["Pixel 7"],
    baseURL: process.env.BASE_URL ?? "http://localhost:3000",
    locale: "pt-BR",
    timezoneId: "America/Sao_Paulo",
    trace: "retain-on-failure",
  },
});
