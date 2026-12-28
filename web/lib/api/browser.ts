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
