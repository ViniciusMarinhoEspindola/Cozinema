import { expect, test } from "vitest";
import { googleHref, signInHref } from "./addresses";

test.each([
  ["/pratos/onigiri", "/entrar?de=%2Fpratos%2Fonigiri"],
  ["/busca?q=pão&pagina=2", "/entrar?de=%2Fbusca%3Fq%3Dp%C3%A3o%26pagina%3D2"],
  ["/", "/entrar"],
  ["/entrar?erro=falhou", "/entrar"],
])("the login remembers %s", (from, href) => {
  expect(signInHref(from)).toBe(href);
});

test("the address to return to is one single parameter", () => {
  expect(googleHref("/busca?q=a&b=1")).toBe(
    "/api/v1/auth/login?returnUrl=%2Fbusca%3Fq%3Da%26b%3D1",
  );
  expect(googleHref(undefined)).toBe("/api/v1/auth/login");
});
