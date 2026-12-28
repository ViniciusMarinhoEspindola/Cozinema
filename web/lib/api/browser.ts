import type { components } from "./schema";

/** Writes that start in the browser. They go through the address of the site, with the session cookie. */
export async function send(
  method: "POST" | "DELETE",
  path: string,
): Promise<"ok" | "signed-out" | "failed"> {
  try {
    const response = await fetch(`/api/v1${path}`, { method });
    if (response.ok) return "ok";
    return response.status === 401 ? "signed-out" : "failed";
  } catch {
    return "failed";
  }
}

export type WriteResult<T> =
  | { status: "ok"; data: T }
  | { status: "refused"; code: string; fields: string[] }
  | { status: "signed-out" }
  | { status: "failed" };

/** A write whose refusal the person can fix. "code" and "fields" are the ones of the API. */
export async function write<T>(
  method: "POST" | "PUT" | "DELETE",
  path: string,
  body?: unknown,
): Promise<WriteResult<T>> {
  try {
    const response = await fetch(`/api/v1${path}`, {
      method,
      ...(body !== undefined && {
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      }),
    });
    if (response.ok) {
      const data = response.status === 204 ? undefined : await response.json();
      return { status: "ok", data: data as T };
    }
    if (response.status === 401) return { status: "signed-out" };
    if (response.status >= 500) return { status: "failed" };
    const problem =
      (await response.json()) as components["schemas"]["ProblemDetails"];
    return {
      status: "refused",
      code: problem.code,
      fields: Object.keys(problem.errors ?? {}),
    };
  } catch {
    return { status: "failed" };
  }
}

/** A read that depends on what the person is typing. Pages are read by the server. Null when it failed. */
export async function readNow<T>(
  path: string,
  signal: AbortSignal,
): Promise<T | null> {
  try {
    const response = await fetch(`/api/v1${path}`, { signal });
    return response.ok ? ((await response.json()) as T) : null;
  } catch {
    return null;
  }
}
