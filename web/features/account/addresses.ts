/** Page that explains the login. "from" is where the person was, to go back there. */
export function signInHref(from: string): string {
  return from === "/" || from.startsWith("/entrar")
    ? "/entrar"
    : `/entrar?${new URLSearchParams({ de: from })}`;
}

/** Leaves the site, so it needs a plain link: a Link of Next.js would open it ahead of time. */
export function googleHref(from: string | undefined): string {
  // The API refuses a path that is not of the site.
  return from
    ? `/api/v1/auth/login?${new URLSearchParams({ returnUrl: from })}`
    : "/api/v1/auth/login";
}
