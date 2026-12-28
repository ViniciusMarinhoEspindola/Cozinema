import { expect, test, vi } from "vitest";
import { renderToStaticMarkup } from "react-dom/server";
import { describePlace, describeTiming } from "./scene-list";
import { Verification } from "./verification";

vi.mock("next/navigation", () => ({ useRouter: () => ({}) }));

const scene = {
  id: "1",
  version: 2,
  titleId: "3",
  titleName: "Aurora",
  episodeId: null,
  season: null,
  episode: null,
  scene: null,
  mediaVersion: "Blu-ray",
  startsAtSeconds: 3750,
  timingStatus: "Unverified",
  verifiedAt: null,
} as const;

test("a scene says where it is and how its time is", () => {
  expect(describePlace(scene)).toBe("Aurora");
  expect(describePlace({ ...scene, season: 5, episode: 9 })).toBe(
    "Aurora, T5 E9",
  );
  expect(describeTiming({ ...scene, startsAtSeconds: null })).toBe(
    "Sem minuto",
  );
  expect(describeTiming(scene)).toBe("1:02:30, falta conferir");
  // 01:00 of the 2nd in UTC is still the 1st in São Paulo.
  expect(describeTiming({ ...scene, verifiedAt: "2026-03-02T01:00:00Z" })).toBe(
    "1:02:30, conferido em 01/03/2026",
  );
});

test("a time can only be verified with the version of the video", () => {
  const render = (changes: object) =>
    renderToStaticMarkup(<Verification scene={{ ...scene, ...changes }} />);

  expect(render({})).toContain("Conferir o minuto 1:02:30");
  expect(render({ mediaVersion: null })).not.toContain("<button");
  expect(render({ startsAtSeconds: null })).not.toContain("<button");
  expect(render({ timingStatus: "Verified" })).toBe("");
});
