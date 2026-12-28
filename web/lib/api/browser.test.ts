import { afterEach, expect, test, vi } from "vitest";
import { send } from "./browser";

afterEach(() => vi.unstubAllGlobals());

test.each([
  [204, "ok"],
  [401, "signed-out"],
  [403, "failed"],
  [503, "failed"],
])("%i becomes %s", async (status, expected) => {
  const fetchMock = vi.fn(async () => new Response(null, { status }));
  vi.stubGlobal("fetch", fetchMock);

  expect(await send("DELETE", "/me")).toBe(expected);
  expect(fetchMock).toHaveBeenCalledWith("/api/v1/me", { method: "DELETE" });
});

test("without a connection it fails without an exception", async () => {
  vi.stubGlobal("fetch", async () => {
    throw new TypeError("offline");
  });

  expect(await send("POST", "/auth/logout")).toBe("failed");
});
