import {
  getRewrittenUrl,
  unstable_doesMiddlewareMatch,
} from "next/experimental/testing/server";
import { NextRequest } from "next/server";
import { afterEach, expect, test, vi } from "vitest";
import { config, proxy } from "./proxy";

afterEach(() => vi.unstubAllEnvs());

test("sends the path and the query to the API", () => {
  vi.stubEnv("API_URL", "http://backend.test:8080");

  const response = proxy(
    new NextRequest("http://localhost:3000/api/v1/search?q=l%C3%A1men&page=2"),
  );

  expect(getRewrittenUrl(response)).toBe(
    "http://backend.test:8080/api/v1/search?q=l%C3%A1men&page=2",
  );
});

test.each(["//evil.test/x", "/../health/live", "/%2e%2e/health/live"])(
  "never leaves the address of the API: /api%s",
  (path) => {
    vi.stubEnv("API_URL", "http://backend.test:8080");

    const rewritten = getRewrittenUrl(
      proxy(new NextRequest(`http://localhost:3000/api${path}`)),
    );

    expect(new URL(rewritten!).origin).toBe("http://backend.test:8080");
  },
);

test.each([
  ["/api/v1/auth/login", true],
  ["/pratos/onigiri", false],
  ["/apiary", false],
])("%s goes through the proxy: %s", (url, expected) => {
  expect(unstable_doesMiddlewareMatch({ config, nextConfig: {}, url })).toBe(
    expected,
  );
});
