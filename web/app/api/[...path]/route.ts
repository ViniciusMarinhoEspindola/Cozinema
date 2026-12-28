import type { NextRequest } from "next/server";
import { apiOrigin } from "@/lib/api/origin";

// Longer than what the API waits for Google (10 s) and for the database (8 s), so its own answer arrives first.
const TIMEOUT_MS = 30_000;

/** The same limit as the API, in WriteLimits.cs. */
const MAX_BODY_BYTES = 512 * 1024;

const CLOSE = { Connection: "close" };

/** Of a body that is too large, how much is read and thrown away. */
const MAX_READ_BYTES = 4 * 1024 * 1024;

/** The rest stays here: the API does not need it, and it could be mistaken for something this server says. */
const REQUEST_HEADERS = [
  "accept",
  "content-type",
  "cookie",
  "if-none-match",
  "origin",
];

/** They describe the connection between the servers, not the answer. */
const CONNECTION_HEADERS = [
  "connection",
  "content-encoding",
  "content-length",
  "keep-alive",
  "transfer-encoding",
];

/**
 * Reads the body before the API answers: an answer sent before the end of it leaves the connection with unread
 * content, and the browser loses this answer or the next one. That is worth it up to a point, and then the
 * connection is closed instead.
 */
async function readBody(body: ReadableStream<Uint8Array>) {
  const kept = new Uint8Array(MAX_BODY_BYTES);
  let size = 0;
  let late = false;
  const reader = body.getReader();
  const timer = setTimeout(() => {
    late = true;
    reader.cancel().catch(() => {});
  }, TIMEOUT_MS);
  try {
    while (size <= MAX_READ_BYTES) {
      const { done, value } = await reader.read();
      if (late) return "late";
      if (done) return size > MAX_BODY_BYTES ? "large" : kept.subarray(0, size);
      if (size + value.byteLength <= MAX_BODY_BYTES) kept.set(value, size);
      size += value.byteLength;
    }
    return "endless";
  } catch (error) {
    if (late) return "late";
    throw error;
  } finally {
    clearTimeout(timer);
  }
}

function problem(
  status: number,
  title: string,
  code: string,
  headers?: Record<string, string>,
) {
  return Response.json(
    { title, status, code },
    {
      status,
      headers: {
        "Cache-Control": "no-store",
        "Content-Type": "application/problem+json",
        ...headers,
      },
    },
  );
}

/**
 * Sends /api to the API, so the browser only knows one address. A rewrite would show the internal address
 * of the API in a header of each answer.
 */
async function forward(request: NextRequest): Promise<Response> {
  const { pathname, search } = request.nextUrl;
  // The setters of URL cannot change the host, whatever the visitor writes.
  const url = new URL(apiOrigin());
  url.pathname = pathname;
  url.search = search;

  const headers = new Headers();
  for (const name of REQUEST_HEADERS) {
    const value = request.headers.get(name);
    if (value !== null) headers.set(name, value);
  }

  try {
    const body = request.body && (await readBody(request.body));
    if (body === "late")
      return problem(408, "Request Timeout", "request_timeout", CLOSE);
    if (body === "endless")
      return problem(413, "Payload Too Large", "payload_too_large", CLOSE);
    if (body === "large")
      return problem(413, "Payload Too Large", "payload_too_large");

    const answer = await fetch(url, {
      method: request.method,
      headers,
      body,
      cache: "no-store",
      // The browser follows it, not this server.
      redirect: "manual",
      signal: AbortSignal.any([
        request.signal,
        AbortSignal.timeout(TIMEOUT_MS),
      ]),
    });

    const answerHeaders = new Headers(answer.headers);
    for (const name of CONNECTION_HEADERS) answerHeaders.delete(name);
    return new Response(answer.body, {
      status: answer.status,
      headers: answerHeaders,
    });
  } catch (error) {
    console.error(
      "API did not answer %s: %s",
      pathname,
      error instanceof Error ? error.name : "",
    );
    return problem(503, "Service Unavailable", "service_unavailable");
  }
}

export { forward as DELETE, forward as GET, forward as POST, forward as PUT };
