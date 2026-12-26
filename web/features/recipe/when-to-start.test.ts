import { expect, test } from "vitest";
import { describeSceneTime, describeWhenToStart } from "./when-to-start";

const at = (minutes: number, seconds = 0) => minutes * 60 + seconds;

test.each([
  [at(62, 30), 15, "Dê o play e comece a cozinhar aos 47 min"],
  [at(15), 15, "Dê o play e comece a cozinhar na mesma hora"],
  [at(3, 30), 10, "Comece a cozinhar 7 min antes do play"],
  // Seconds always round to the minute before
  [at(15, 59), 15, "Dê o play e comece a cozinhar na mesma hora"],
  [at(14, 59), 15, "Comece a cozinhar 1 min antes do play"],
  [at(0), 5, "Comece a cozinhar 5 min antes do play"],
  [at(80), 15, "Dê o play e comece a cozinhar aos 65 min (1h05)"],
])("scene at %i s, %i min to cook: %s", (scene, minutes, text) => {
  expect(describeWhenToStart(scene, minutes)).toBe(text);
});

test("the time of the scene ignores the seconds", () => {
  expect(describeSceneTime(at(62, 59))).toBe(
    "A comida aparece aos 62 min (1h02)",
  );
});
