import type { NextRequest } from "next/server";
import { apiOrigin } from "@/lib/api/origin";

// Longer than what the API waits for Google (10 s) and for the database (8 s), so its own answer arrives first.
const TIMEOUT_MS = 30_000;

/** The same limit as the API, in WriteLimits.cs. */
const MAX_BODY_BYTES = 512 * 1024;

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
 * Reads the body to its end, even when it is too large, and only then answers null. An answer sent before that
 * leaves the connection with unread content, and the browser loses this answer or the next one.
 */
async function readBody(body: ReadableStream<Uint8Array<ArrayBuffer>>) {
  const chunks: Uint8Array<ArrayBuffer>[] = [];
  let size = 0;
  const reader = body.getReader();
  for (;;) {
    const { done, value } = await reader.read();
    if (done) return size > MAX_BODY_BYTES ? null : new Blob(chunks);
    size += value.byteLength;
    if (size > MAX_BODY_BYTES) chunks.length = 0;
    else chunks.push(value);
  }
}

function problem(status: number, title: string, code: string) {
  return Response.json(
    { title, status, code },
    {
      status,
      headers: {
        "Cache-Control": "no-store",
        "Content-Type": "application/problem+json",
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
    if (request.body && !body)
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
