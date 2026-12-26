import { afterEach, expect, test, vi } from "vitest";
import { pageMetadata } from "./site";

afterEach(() => vi.unstubAllEnvs());

test("every address uses the configured site", () => {
  vi.stubEnv("SITE_URL", "https://site.test");
  const metadata = pageMetadata({
    title: "Onigiri",
    description: "Receitas.",
    path: "/pratos/onigiri",
    image: "/imagens/onigiri",
  });

  expect(metadata.alternates?.canonical).toBe(
    "https://site.test/pratos/onigiri",
  );
  expect(metadata.openGraph).toMatchObject({
    title: "Onigiri",
    url: "https://site.test/pratos/onigiri",
    images: [{ url: "https://site.test/imagens/onigiri" }],
  });
});
