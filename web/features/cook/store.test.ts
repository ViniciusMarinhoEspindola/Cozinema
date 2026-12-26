import { afterEach, beforeEach, expect, test, vi } from "vitest";
import type { CookStep } from "./session";
import { createCookStore } from "./store";

const steps: CookStep[] = [
  { text: "Cozinhe.", timerSeconds: 60 },
  { text: "Sirva.", timerSeconds: null },
];
const saved = new Map<string, string>();
const storage = {
  getItem: (key: string) => saved.get(key) ?? null,
  setItem: (key: string, value: string) => void saved.set(key, value),
  removeItem: (key: string) => void saved.delete(key),
};
const page = new EventTarget();

beforeEach(() => {
  saved.clear();
  vi.useFakeTimers({ now: 1_800_000_000_000 });
  vi.stubGlobal("localStorage", storage);
  vi.stubGlobal("document", page);
});
afterEach(() => {
  vi.useRealTimers();
  vi.unstubAllGlobals();
});

function open(recipe = "r1", of = steps) {
  const store = createCookStore(recipe, of);
  const listener = vi.fn();
  return { ...store, listener, close: store.subscribe(listener) };
}

test("opening without doing anything saves nothing", () => {
  expect(open().getSnapshot()).toMatchObject({
    origin: "new",
    session: { step: 0 },
  });
  expect(saved.size).toBe(0);
});

test("comes back to the same step, timer and servings, only in the same recipe", () => {
  const first = open();
  first.dispatch({ type: "start", step: 0 }, 5);
  first.dispatch({ type: "go", step: 1 }, 5);
  first.close();
  vi.advanceTimersByTime(20_000);

  const { origin, session, now } = open().getSnapshot();
  expect(origin).toBe("resumed");
  expect(session).toMatchObject({ step: 1, servings: 5 });
  expect(session.timers[0]).toEqual({ state: "running", endsAt: now + 40_000 });
  expect(open("r2").getSnapshot().origin).toBe("new");
});

test("the timer ends by itself while the page is open", () => {
  const store = open();
  store.dispatch({ type: "start", step: 0 }, 1);
  vi.advanceTimersByTime(60_000);

  expect(store.getSnapshot().session.timers[0]?.state).toBe("finished");
});

test("a timer that was running goes on after a reload, before anything is touched", () => {
  const first = open();
  first.dispatch({ type: "start", step: 0 }, 1);
  first.close();

  const reloaded = open();
  vi.advanceTimersByTime(60_000);
  expect(reloaded.listener).toHaveBeenCalled();
  expect(reloaded.getSnapshot().session.timers[0]?.state).toBe("finished");
});

test("the clock stops without timers and after the page is closed", () => {
  const store = open();
  vi.advanceTimersByTime(5000);
  expect(vi.getTimerCount()).toBe(0);

  store.dispatch({ type: "start", step: 0 }, 1);
  expect(vi.getTimerCount()).toBe(1);
  store.dispatch({ type: "pause", step: 0 }, 1);
  expect(vi.getTimerCount()).toBe(0);
  store.dispatch({ type: "start", step: 0 }, 1);
  store.close();
  expect(vi.getTimerCount()).toBe(0);
});

test("a page that slept updates as soon as it is visible", () => {
  const store = open();
  store.dispatch({ type: "start", step: 0 }, 1);
  vi.setSystemTime(Date.now() + 600_000);
  page.dispatchEvent(new Event("visibilitychange"));

  expect(store.getSnapshot().session.timers[0]?.state).toBe("finished");
});

test("a recipe that changed starts again and says why", () => {
  open().dispatch({ type: "go", step: 1 }, 1);
  const changed = [{ ...steps[0]!, text: "Asse." }, steps[1]!];

  expect(open("r1", changed).getSnapshot()).toMatchObject({
    origin: "recipe-changed",
    session: { step: 0 },
  });
  expect(saved.size).toBe(0);
});

test("restarting and finishing forget the progress", () => {
  for (const end of ["restart", "finish"] as const) {
    const store = open();
    store.dispatch({ type: "start", step: 0 }, 1);
    store[end]();

    expect(saved.size).toBe(0);
    expect(store.getSnapshot()).toMatchObject({
      done: end === "finish",
      session: { step: 0, timers: {} },
    });
    store.close();
  }
});

test("after finishing, opening again starts from the first step", () => {
  const store = open();
  store.finish();
  store.close();

  expect(store.getSnapshot()).toMatchObject({
    done: false,
    session: { step: 0 },
  });
});

test("works while open when the browser blocks the storage", () => {
  const blocked = () => {
    throw new DOMException("denied", "SecurityError");
  };
  vi.stubGlobal("localStorage", {
    getItem: blocked,
    setItem: blocked,
    removeItem: blocked,
  });
  const store = open();
  store.dispatch({ type: "go", step: 1 }, 1);
  store.dispatch({ type: "start", step: 0 }, 1);

  expect(store.getSnapshot().session).toMatchObject({
    step: 1,
    timers: { 0: { state: "running" } },
  });
  store.finish();
  expect(store.getSnapshot().done).toBe(true);
});
