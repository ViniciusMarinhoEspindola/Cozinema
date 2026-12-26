import { expect, test } from "vitest";
import {
  type CookAction,
  type CookSession,
  type CookStep,
  EXPIRES_MS,
  isRinging,
  newSession,
  parseSession,
  reduce,
  remainingMs,
  RING_MS,
  signSteps,
  tick,
} from "./session";

const steps: CookStep[] = [
  { text: "Cozinhe o ovo.", timerSeconds: 480 },
  { text: "Descasque.", timerSeconds: null },
  { text: "Cozinhe o macarrão.", timerSeconds: 180 },
];
const NOW = 1_800_000_000_000;
const signature = signSteps(steps);

/** Applies actions, each one at a number of seconds from the start. */
function play(
  ...actions: [seconds: number, type: CookAction["type"], step: number][]
) {
  return actions.reduce<CookSession>(
    (session, [seconds, type, step]) =>
      reduce(
        tick(session, NOW + seconds * 1000),
        { type, step },
        steps,
        NOW + seconds * 1000,
      ),
    newSession(steps, NOW),
  );
}
const secondsLeft = (session: CookSession, step: number, at: number) =>
  remainingMs(session.timers[step], steps[step]!, NOW + at * 1000) / 1000;

test("a timer counts from the moment it starts, also in another step", () => {
  const session = play([10, "start", 0], [20, "go", 1]);

  expect(session.step).toBe(1);
  expect(secondsLeft(session, 0, 10)).toBe(480);
  expect(secondsLeft(session, 0, 110)).toBe(380);
});

test("a paused timer stops and goes on from the same point", () => {
  const paused = play([0, "start", 0], [100, "pause", 0]);
  expect(secondsLeft(paused, 0, 5000)).toBe(380);

  const again = play([0, "start", 0], [100, "pause", 0], [5000, "start", 0]);
  expect(secondsLeft(again, 0, 5080)).toBe(300);
});

test("reset takes a timer back to the whole time, stopped, from any state", () => {
  for (const session of [
    play([0, "start", 0], [100, "reset", 0]),
    play([0, "start", 0], [100, "pause", 0], [110, "reset", 0]),
    play([0, "start", 0], [500, "reset", 0]),
  ]) {
    expect(session.timers).toEqual({});
    expect(secondsLeft(session, 0, 9999)).toBe(480);
  }
});

test("actions that do not fit the state change nothing", () => {
  const running = play([0, "start", 0]);
  const at = NOW + 1000;

  expect(reduce(running, { type: "start", step: 0 }, steps, at)).toBe(running);
  expect(reduce(running, { type: "silence", step: 0 }, steps, at)).toBe(
    running,
  );
  expect(reduce(running, { type: "pause", step: 2 }, steps, at)).toBe(running);
  expect(reduce(running, { type: "start", step: 1 }, steps, at)).toBe(running);
  expect(reduce(running, { type: "go", step: 3 }, steps, at)).toBe(running);
  expect(reduce(running, { type: "go", step: -1 }, steps, at)).toBe(running);
});

test("timers of different steps run together and end on their own time", () => {
  const session = play([0, "start", 0], [60, "start", 2]);

  const first = tick(session, NOW + 240_000);
  expect(first.timers[2]?.state).toBe("finished");
  expect(first.timers[0]?.state).toBe("running");
  expect(tick(first, NOW + 480_000).timers[0]?.state).toBe("finished");
});

test("two timers can end at the same moment", () => {
  const session = tick(play([0, "start", 0], [300, "start", 2]), NOW + 480_000);

  expect(isRinging(session.timers[0], NOW + 480_000)).toBe(true);
  expect(isRinging(session.timers[2], NOW + 480_000)).toBe(true);
});

test("without an end, tick returns the same session", () => {
  const session = play([0, "start", 0]);
  expect(tick(session, NOW + 479_999)).toBe(session);
});

test("the alert lasts one minute or until the person stops it", () => {
  const end = NOW + 480_000;
  const session = tick(play([0, "start", 0]), end);

  expect(isRinging(session.timers[0], end + RING_MS - 1)).toBe(true);
  expect(isRinging(session.timers[0], end + RING_MS)).toBe(false);

  const silenced = reduce(
    session,
    { type: "silence", step: 0 },
    steps,
    end + 1000,
  );
  expect(isRinging(silenced.timers[0], end + 1000)).toBe(false);
});

test("a timer that ended with the page closed keeps when it ended and rings on return", () => {
  const saved = JSON.stringify(play([0, "start", 0]));
  const back = NOW + 3_600_000;
  const session = tick(
    parseSession(saved, signature, back) as CookSession,
    back,
  );

  expect(session.timers[0]).toEqual({
    state: "finished",
    endedAt: NOW + 480_000,
    noticedAt: back,
    silenced: false,
  });
  expect(isRinging(session.timers[0], back)).toBe(true);
});

test("a clock that goes back never shows more than the whole time", () => {
  expect(secondsLeft(play([0, "start", 0]), 0, -3600)).toBe(480);
});

test("what was saved comes back the same", () => {
  const session = {
    ...play([0, "start", 0], [5, "start", 2], [9, "pause", 2], [10, "go", 2]),
    servings: 5,
  };
  expect(
    parseSession(JSON.stringify(session), signature, NOW + 20_000),
  ).toEqual(session);
});

test("a session ends 24 hours after its last use", () => {
  const saved = JSON.stringify(play([0, "go", 1]));

  expect(parseSession(saved, signature, NOW + EXPIRES_MS)).not.toBeNull();
  expect(parseSession(saved, signature, NOW + EXPIRES_MS + 1)).toBeNull();
});

test.each([
  [
    "text",
    [
      { ...steps[0]!, text: "Cozinhe o ovo por mais tempo." },
      ...steps.slice(1),
    ],
  ],
  ["timer", [{ ...steps[0]!, timerSeconds: 481 }, ...steps.slice(1)]],
  ["number of steps", steps.slice(1)],
  ["order", [...steps].reverse()],
])("a different %s discards the session", (_, changed) => {
  const saved = JSON.stringify(play([0, "go", 1]));
  expect(parseSession(saved, signSteps(changed), NOW)).toBe("changed");
});

const valid = play([0, "start", 0]);
test.each([
  null,
  "",
  "{",
  "[]",
  "1",
  JSON.stringify({ ...valid, step: 3 }),
  JSON.stringify({ ...valid, step: 1.5 }),
  JSON.stringify({ ...valid, servings: "2" }),
  JSON.stringify({ ...valid, updatedAt: "today" }),
  JSON.stringify({ ...valid, timers: [] }),
  JSON.stringify({ ...valid, timers: { 9: valid.timers[0] } }),
  JSON.stringify({ ...valid, timers: { 0: { state: "running" } } }),
  JSON.stringify({ ...valid, timers: { 0: { state: "other", endsAt: 1 } } }),
])("broken content is ignored: %s", (text) => {
  expect(parseSession(text, signature, NOW)).toBeNull();
});
