/** Read on each request: the same image of the site runs with more than one API. */
export function apiOrigin(): string {
  return process.env.API_URL ?? "http://localhost:5080";
}
