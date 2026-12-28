"use client";

import { useEffect } from "react";

// Once for each time the site is opened, not for each page.
let asked = false;

/**
 * The API renews the cookie when it is used, but the pages are made by the server, where the new cookie
 * would be lost. This request comes from the browser, so it keeps it.
 */
export function KeepSession() {
  useEffect(() => {
    if (asked) return;
    asked = true;
    // Reads the answer to the end, because the browser keeps the connection busy until then.
    // Without an answer, the session goes on with the time it had.
    fetch("/api/v1/me")
      .then((response) => response.arrayBuffer())
      .catch(() => {});
  }, []);
  return null;
}
