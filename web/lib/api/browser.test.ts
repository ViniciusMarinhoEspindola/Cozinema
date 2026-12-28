import { afterEach, expect, test, vi } from "vitest";
import { readNow, send, write } from "./browser";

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

test("a write sends JSON and gives back what was saved", async () => {
  const fetchMock = vi.fn(async () => Response.json({ id: "1" }));
  vi.stubGlobal("fetch", fetchMock);

  expect(await write("PUT", "/admin/titles/1?version=2", { name: "A" })).toEqual(
    { status: "ok", data: { id: "1" } },
  );
  expect(fetchMock).toHaveBeenCalledWith("/api/v1/admin/titles/1?version=2", {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: '{"name":"A"}',
  });
});

test("a refused write says why and in which field", async () => {
  vi.stubGlobal("fetch", async () =>
    Response.json(
      { code: "invalid_request", errors: { year: ["..."] } },
      { status: 400 },
    ),
  );

  expect(await write("POST", "/admin/titles", {})).toEqual({
    status: "refused",
    code: "invalid_request",
    fields: ["year"],
  });
});

test.each([
  [new Response(null, { status: 204 }), { status: "ok", data: undefined }],
  [new Response(null, { status: 401 }), { status: "signed-out" }],
  [new Response(null, { status: 503 }), { status: "failed" }],
  [new Response("not JSON", { status: 400 }), { status: "failed" }],
])("other answers of a write", async (response, expected) => {
  vi.stubGlobal("fetch", async () => response);

  expect(await write("DELETE", "/admin/titles/1?version=2")).toEqual(expected);
});

test("a read that fails gives nothing", async () => {
  const { signal } = new AbortController();
  vi.stubGlobal("fetch", async () => Response.json({ total: 1 }));
  expect(await readNow("/admin/titles", signal)).toEqual({ total: 1 });

  vi.stubGlobal("fetch", async () => new Response(null, { status: 500 }));
  expect(await readNow("/admin/titles", signal)).toBeNull();
});
