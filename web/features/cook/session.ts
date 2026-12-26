export type CookStep = { text: string; timerSeconds: number | null };

/** A timer that was never started, or was set back to zero, does not exist. */
export type Timer =
  /** Keeps the moment it ends, not a countdown, so it is right even after the page sleeps. */
  | { state: "running"; endsAt: number }
  | { state: "paused"; remainingMs: number }
  /** "noticedAt" is when the page saw the end, which is later if it was closed. */
  | {
      state: "finished";
      endedAt: number;
      noticedAt: number;
      silenced: boolean;
    };

/** Progress in one recipe. It only exists in the browser. Times are in milliseconds. */
export type CookSession = {
  /** Which version of the steps this progress belongs to. */
  signature: string;
  step: number;
  servings: number | null;
  /** By the position of the step. */
  timers: Readonly<Record<number, Timer>>;
  updatedAt: number;
};

export type CookAction =
  | { type: "go"; step: number }
  | { type: "start" | "pause" | "reset" | "silence"; step: number };

export const RING_MS = 60_000;
export const EXPIRES_MS = 24 * 60 * 60_000;

/** Changes when a text or a timer changes (FNV-1a). */
export function signSteps(steps: readonly CookStep[]): string {
  let hash = 0x811c9dc5;
  for (const char of JSON.stringify(
    steps.map((step) => [step.text, step.timerSeconds]),
  )) {
    hash = Math.imul(hash ^ char.codePointAt(0)!, 0x01000193);
  }
  return `${steps.length}-${(hash >>> 0).toString(36)}`;
}

export function newSession(
  steps: readonly CookStep[],
  now: number,
): CookSession {
  return {
    signature: signSteps(steps),
    step: 0,
    servings: null,
    timers: {},
    updatedAt: now,
  };
}

export function remainingMs(
  timer: Timer | undefined,
  step: CookStep,
  now: number,
): number {
  const total = (step.timerSeconds ?? 0) * 1000;
  if (!timer) return total;
  if (timer.state === "paused") return timer.remainingMs;
  if (timer.state === "finished") return 0;
  // Never more than the whole time, even if the clock of the device went back.
  return Math.min(total, Math.max(0, timer.endsAt - now));
}

export function isRinging(timer: Timer | undefined, now: number): boolean {
  return (
    timer?.state === "finished" &&
    !timer.silenced &&
    now < timer.noticedAt + RING_MS
  );
}

/** Finishes the timers whose time has come. Returns the same session when there is none. */
export function tick(session: CookSession, now: number): CookSession {
  const ended = Object.entries(session.timers).flatMap(([step, timer]) =>
    timer.state === "running" && timer.endsAt <= now
      ? [
          [
            step,
            {
              state: "finished",
              endedAt: timer.endsAt,
              noticedAt: now,
              silenced: false,
            },
          ],
        ]
      : [],
  );
  if (ended.length === 0) return session;
  return {
    ...session,
    timers: { ...session.timers, ...Object.fromEntries(ended) },
  };
}

export function reduce(
  session: CookSession,
  action: CookAction,
  steps: readonly CookStep[],
  now: number,
): CookSession {
  const step = steps[action.step];
  if (!step) return session;
  if (action.type === "go")
    return { ...session, step: action.step, updatedAt: now };

  const timers = { ...session.timers };
  const timer = timers[action.step];
  switch (action.type) {
    case "start":
      if (step.timerSeconds === null || (timer && timer.state !== "paused"))
        return session;
      timers[action.step] = {
        state: "running",
        endsAt: now + remainingMs(timer, step, now),
      };
      break;
    case "pause":
      if (timer?.state !== "running") return session;
      timers[action.step] = {
        state: "paused",
        remainingMs: remainingMs(timer, step, now),
      };
      break;
    case "silence":
      if (timer?.state !== "finished") return session;
      timers[action.step] = { ...timer, silenced: true };
      break;
    case "reset":
      delete timers[action.step];
  }
  return { ...session, timers, updatedAt: now };
}

const isObject = (value: unknown): value is Record<string, unknown> =>
  typeof value === "object" && value !== null && !Array.isArray(value);
const isTime = (value: unknown): value is number =>
  Number.isFinite(value) && (value as number) >= 0;

function isTimer(value: unknown): value is Timer {
  if (!isObject(value)) return false;
  if (value.state === "running") return isTime(value.endsAt);
  if (value.state === "paused") return isTime(value.remainingMs);
  return (
    value.state === "finished" &&
    isTime(value.endedAt) &&
    isTime(value.noticedAt) &&
    typeof value.silenced === "boolean"
  );
}

/**
 * Reads what the browser kept. "changed" means that the recipe is not the same anymore: going on
 * could lead to the wrong step. Anything expired or broken is as if it did not exist.
 */
export function parseSession(
  text: string | null,
  signature: string,
  now: number,
): CookSession | "changed" | null {
  let value: unknown;
  try {
    value = JSON.parse(text ?? "null");
  } catch {
    return null;
  }
  if (
    !isObject(value) ||
    !isTime(value.updatedAt) ||
    now - value.updatedAt > EXPIRES_MS
  ) {
    return null;
  }
  if (value.signature !== signature) return "changed";

  // The signature starts with the number of steps.
  const stepCount = Number.parseInt(signature, 10);
  const isStep = (step: unknown) =>
    Number.isInteger(step) &&
    (step as number) >= 0 &&
    (step as number) < stepCount;
  const { step, servings, timers, updatedAt } = value;
  if (
    !isStep(step) ||
    !(servings === null || isTime(servings)) ||
    !isObject(timers) ||
    !Object.entries(timers).every(
      ([key, timer]) => isStep(Number(key)) && isTimer(timer),
    )
  ) {
    return null;
  }
  return {
    signature,
    step: step as number,
    servings,
    timers: timers as Record<number, Timer>,
    updatedAt,
  };
}
