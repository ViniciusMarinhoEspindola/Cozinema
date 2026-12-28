import type { NextRequest } from "next/server";
import { apiOrigin } from "@/lib/api/origin";

// Longer than what the API waits for Google (10 s) and for the database (8 s), so its own answer arrives first.
const TIMEOUT_MS = 30_000;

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
    const answer = await fetch(url, {
      method: request.method,
      headers,
      body: request.body,
      // Required by Node.js to send a body as it arrives.
      duplex: "half",
      cache: "no-store",
      // The browser follows it, not this server.
      redirect: "manual",
      signal: AbortSignal.any([
        request.signal,
        AbortSignal.timeout(TIMEOUT_MS),
      ]),
    } as RequestInit);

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
    return Response.json(
      {
        title: "Service Unavailable",
        status: 503,
        code: "service_unavailable",
      },
      {
        status: 503,
        headers: {
          "Cache-Control": "no-store",
          "Content-Type": "application/problem+json",
        },
      },
    );
  }
}

export { forward as DELETE, forward as GET, forward as POST, forward as PUT };
