import { type CookSession, parseSession } from "./session";

const PREFIX = "cozinema:cook:";

// Every access can throw: the browser may block the storage or have no space left. Cook mode
// goes on without it, and only loses the progress when the page is closed.

export function readSession(recipeId: string, signature: string, now: number) {
  try {
    return parseSession(
      localStorage.getItem(PREFIX + recipeId),
      signature,
      now,
    );
  } catch {
    return null;
  }
}

export function writeSession(recipeId: string, session: CookSession) {
  try {
    localStorage.setItem(PREFIX + recipeId, JSON.stringify(session));
  } catch {}
}

export function removeSession(recipeId: string) {
  try {
    localStorage.removeItem(PREFIX + recipeId);
  } catch {}
}
