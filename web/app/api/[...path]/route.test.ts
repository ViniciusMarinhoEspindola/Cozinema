import { NextRequest } from "next/server";
import { afterEach, beforeEach, expect, test, vi } from "vitest";
import { GET, POST } from "./route";

const fetchMock = vi.fn<typeof fetch>();

beforeEach(() => {
  vi.stubGlobal("fetch", fetchMock);
  vi.stubEnv("API_URL", "http://backend.test:8080");
  vi.spyOn(console, "error").mockImplementation(() => {});
});

afterEach(() => {
  vi.useRealTimers();
  vi.unstubAllGlobals();
  vi.unstubAllEnvs();
  vi.restoreAllMocks();
  fetchMock.mockReset();
});

const sent = () => {
  const [url, init] = fetchMock.mock.calls[0]!;
  return { url: String(url), init: init!, headers: new Headers(init!.headers) };
};

test("sends the address, the session and the origin, and nothing else about the visitor", async () => {
  fetchMock.mockResolvedValue(Response.json({}));

  await POST(
    new NextRequest("http://localhost:3000/api/v1/items?q=l%C3%A1men&page=2", {
      method: "POST",
      body: '{"a":1}',
      headers: {
        "Content-Type": "application/json",
        Cookie: "session=1",
        Origin: "http://localhost:3000",
        "X-Forwarded-Host": "evil.test",
      },
    }),
  );

  const { url, init, headers } = sent();
  expect(url).toBe("http://backend.test:8080/api/v1/items?q=l%C3%A1men&page=2");
  expect(init.method).toBe("POST");
  expect(await new Response(init.body).text()).toBe('{"a":1}');
  expect(Object.fromEntries(headers)).toEqual({
    "content-type": "application/json",
    cookie: "session=1",
    origin: "http://localhost:3000",
  });
});

test("gives back a redirect with each cookie, without following it", async () => {
  const headers = new Headers({
    Location: "/pratos/onigiri",
    "Content-Length": "0",
  });
  headers.append("Set-Cookie", "a=1; path=/");
  headers.append("Set-Cookie", "b=2; path=/");
  fetchMock.mockResolvedValue(new Response(null, { status: 302, headers }));

  const answer = await GET(
    new NextRequest("http://localhost:3000/api/v1/auth/callback"),
  );

  expect(sent().init.redirect).toBe("manual");
  expect(answer.status).toBe(302);
  expect(answer.headers.get("location")).toBe("/pratos/onigiri");
  expect(answer.headers.getSetCookie()).toEqual(["a=1; path=/", "b=2; path=/"]);
  expect(answer.headers.has("content-length")).toBe(false);
});

test.each([204, 304])("%i has no body", async (status) => {
  fetchMock.mockResolvedValue(new Response(null, { status }));

  const answer = await GET(
    new NextRequest("http://localhost:3000/api/v1/search"),
  );

  expect([answer.status, answer.body]).toEqual([status, null]);
});

/** Counts what was read, in pieces of 64 KB. */
function upload(bytes: number) {
  let left = bytes;
  const body = new ReadableStream<Uint8Array>({
    pull(controller) {
      const size = Math.min(left, 64 * 1024);
      if (size === 0) return controller.close();
      left -= size;
      controller.enqueue(new Uint8Array(size));
    },
  });
  const request = new NextRequest("http://localhost:3000/api/v1/items", {
    method: "POST",
    body,
    duplex: "half",
  });
  return { request, unread: () => left };
}

test("a body of 512 KB is sent only after it arrived whole", async () => {
  const { request, unread } = upload(512 * 1024);
  let unreadWhenSent = -1;
  fetchMock.mockImplementation(async () => {
    unreadWhenSent = unread();
    return Response.json({});
  });

  expect((await POST(request)).status).toBe(200);

  expect(unreadWhenSent).toBe(0);
  expect((await new Response(sent().init.body).blob()).size).toBe(512 * 1024);
});

test("a larger body is read to its end and refused without the API", async () => {
  const { request, unread } = upload(512 * 1024 + 1);

  const answer = await POST(request);

  expect(answer.status).toBe(413);
  expect(await answer.json()).toMatchObject({ code: "payload_too_large" });
  expect(unread()).toBe(0);
  expect(fetchMock).not.toHaveBeenCalled();
});

test("a body without end stops being read, and the connection closes", async () => {
  const { request, unread } = upload(50 * 1024 * 1024);

  const answer = await POST(request);

  expect(answer.status).toBe(413);
  expect(answer.headers.get("connection")).toBe("close");
  expect(unread()).toBeGreaterThan(45 * 1024 * 1024);
  expect(fetchMock).not.toHaveBeenCalled();
});

test("a body that never finishes is given up on", async () => {
  vi.useFakeTimers();
  const request = new NextRequest("http://localhost:3000/api/v1/items", {
    method: "POST",
    body: new ReadableStream(),
    duplex: "half",
  });

  const answering = POST(request);
  await vi.advanceTimersByTimeAsync(30_000);
  const answer = await answering;

  expect(answer.status).toBe(408);
  expect(answer.headers.get("connection")).toBe("close");
  expect(fetchMock).not.toHaveBeenCalled();
});

test("without the API, answers 503 and does not show its address", async () => {
  fetchMock.mockRejectedValue(
    new TypeError("connect ECONNREFUSED backend.test:8080"),
  );

  const answer = await GET(
    new NextRequest("http://localhost:3000/api/v1/search"),
  );

  expect(answer.status).toBe(503);
  expect(answer.headers.get("cache-control")).toBe("no-store");
  const body = await answer.text();
  expect(JSON.parse(body)).toMatchObject({ code: "service_unavailable" });
  expect(body).not.toContain("backend");
});

test.each(["//evil.test/x", "/../health/live", "/%2e%2e/health/live"])(
  "never leaves the address of the API: /api%s",
  async (path) => {
    fetchMock.mockResolvedValue(Response.json({}));

    await GET(new NextRequest(`http://localhost:3000/api${path}`));

    expect(new URL(sent().url).origin).toBe("http://backend.test:8080");
  },
);
