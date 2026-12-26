import {
  type CookAction,
  type CookSession,
  type CookStep,
  newSession,
  reduce,
  signSteps,
  tick,
} from "./session";
import { readSession, removeSession, writeSession } from "./storage";

export type CookState = {
  session: CookSession;
  /** Moment the times on the screen refer to. */
  now: number;
  /** Where the session came from. It is only of interest until the person does something. */
  origin: "new" | "resumed" | "recipe-changed";
  done: boolean;
};

const TICK_MS = 250;

/** Progress of a recipe, for useSyncExternalStore. It only touches the browser when read. */
export function createCookStore(recipeId: string, steps: readonly CookStep[]) {
  const listeners = new Set<() => void>();
  let state: CookState | null = null;
  let interval: ReturnType<typeof setInterval> | undefined;

  function load(): CookState {
    const now = Date.now();
    const saved = readSession(recipeId, signSteps(steps), now);
    if (saved === null || saved === "changed") {
      if (saved) removeSession(recipeId);
      const origin = saved ? "recipe-changed" : "new";
      return { session: newSession(steps, now), now, origin, done: false };
    }
    const session = tick(saved, now);
    if (session !== saved) writeSession(recipeId, session);
    return { session, now, origin: "resumed", done: false };
  }

  function set(next: CookState) {
    state = next;
    schedule();
    listeners.forEach((listener) => listener());
  }

  function update() {
    const current = getSnapshot();
    const now = Date.now();
    const session = tick(current.session, now);
    if (session !== current.session) writeSession(recipeId, session);
    set({ ...current, session, now });
  }

  /** The clock only runs while somebody is looking and there is a timer that moves. */
  function schedule() {
    const moving = Object.values(state?.session.timers ?? {}).some(
      (timer) => timer.state !== "paused",
    );
    if (listeners.size > 0 && moving) interval ??= setInterval(update, TICK_MS);
    else {
      clearInterval(interval);
      interval = undefined;
    }
  }

  function getSnapshot(): CookState {
    return (state ??= load());
  }

  return {
    getSnapshot,

    subscribe(listener: () => void) {
      listeners.add(listener);
      // The browser slows down or stops the clock of a hidden page.
      document.addEventListener("visibilitychange", update);
      // React may subscribe before the first read, and the clock depends on the saved timers.
      getSnapshot();
      schedule();
      return () => {
        listeners.delete(listener);
        document.removeEventListener("visibilitychange", update);
        schedule();
        // Next.js keeps the page in memory. Coming back to a finished recipe starts it again.
        if (state?.done) state = null;
      };
    },

    dispatch(action: CookAction, servings: number) {
      const now = Date.now();
      const current = getSnapshot();
      const session = {
        ...reduce(tick(current.session, now), action, steps, now),
        servings,
      };
      writeSession(recipeId, session);
      set({ session, now, origin: "new", done: false });
    },

    restart() {
      const now = Date.now();
      removeSession(recipeId);
      set({ session: newSession(steps, now), now, origin: "new", done: false });
    },

    finish() {
      const now = Date.now();
      removeSession(recipeId);
      set({ session: newSession(steps, now), now, origin: "new", done: true });
    },
  };
}
