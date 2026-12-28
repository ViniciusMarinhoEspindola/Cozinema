import { afterEach, beforeEach, expect, test, vi } from "vitest";
import { getAccount, getDish, searchDishes } from "./client";

vi.mock("next/server", () => ({ connection: async () => {} }));

const cookieJar = new Map<string, { name: string; value: string }>();
vi.mock("next/headers", () => ({ cookies: async () => cookieJar }));

const fetchMock = vi.fn<typeof fetch>();

beforeEach(() => {
  vi.stubGlobal("fetch", fetchMock);
  vi.stubEnv("API_URL", "http://backend.test");
  vi.spyOn(console, "error").mockImplementation(() => {});
});

afterEach(() => {
  vi.unstubAllGlobals();
  vi.unstubAllEnvs();
  vi.restoreAllMocks();
  fetchMock.mockReset();
});

const requestedUrl = () => String(fetchMock.mock.calls[0]?.[0]);

test("200 returns the data", async () => {
  fetchMock.mockResolvedValue(Response.json({ slug: "onigiri" }));

  expect(await getDish("onigiri")).toEqual({ status: "ok", data: { slug: "onigiri" } });
  expect(requestedUrl()).toBe("http://backend.test/api/v1/dishes/onigiri");
});

test.each([
  [404, "not-found"],
  [400, "invalid"],
  [500, "unavailable"],
  [503, "unavailable"],
])("%i becomes %s", async (httpStatus, status) => {
  fetchMock.mockResolvedValue(Response.json({ code: "any" }, { status: httpStatus }));

  expect(await getDish("onigiri")).toEqual({ status });
});

test.each([new TypeError("fetch failed"), new DOMException("late", "TimeoutError")])(
  "no answer becomes unavailable: %s",
  async (error) => {
    fetchMock.mockRejectedValue(error);

    expect(await getDish("onigiri")).toEqual({ status: "unavailable" });
  },
);

test("an answer that is not JSON becomes unavailable", async () => {
  fetchMock.mockResolvedValue(new Response("<html>"));

  expect(await getDish("onigiri")).toEqual({ status: "unavailable" });
});

test("every request has a time limit", async () => {
  fetchMock.mockResolvedValue(Response.json({}));
  await getDish("onigiri");

  expect(fetchMock.mock.calls[0]?.[1]?.signal).toBeInstanceOf(AbortSignal);
});

test("text from the person cannot change the address", async () => {
  fetchMock.mockImplementation(async () => Response.json({}));

  await getDish("../search?q=x#y");
  expect(requestedUrl()).toBe("http://backend.test/api/v1/dishes/..%2Fsearch%3Fq%3Dx%23y");

  fetchMock.mockClear();
  await searchDishes({ q: "pão & queijo&page=9", page: 1, anime: true });
  const url = new URL(requestedUrl());
  expect(Object.fromEntries(url.searchParams)).toEqual({
    q: "pão & queijo&page=9",
    page: "1",
    anime: "true",
  });
});

test("the log does not have what the person typed", async () => {
  fetchMock.mockResolvedValue(new Response(null, { status: 503 }));
  await searchDishes({ q: "segredo" });

  expect(console.error).toHaveBeenCalled();
  expect(JSON.stringify(vi.mocked(console.error).mock.calls)).not.toContain("segredo");
});

test("the account is only asked for with a session, and only it receives the cookie", async () => {
  expect(await getAccount()).toEqual({ status: "signed-out" });
  expect(fetchMock).not.toHaveBeenCalled();

  cookieJar.set("__Host-cozinema", { name: "__Host-cozinema", value: "secret" });
  fetchMock.mockImplementation(async () => Response.json({}, { status: 401 }));
  expect(await getAccount()).toEqual({ status: "signed-out" });
  await getDish("lamen");

  const sentCookies = fetchMock.mock.calls.map(([, init]) => new Headers(init?.headers).get("cookie"));
  expect(sentCookies).toEqual(["__Host-cozinema=secret", null]);
});
