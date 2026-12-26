import { expect, test } from "vitest";
import { describeAppearance, describeTitle } from "./describe";

const title = {
  slug: "x",
  name: "X",
  type: "Series",
  isAnime: false,
  year: 1994,
} as const;
const movie = { ...title, type: "Movie", year: 2001 } as const;

test.each([
  ["Filme, 2001", { title: movie, season: null, episode: null }],
  [
    "Filme, 2001",
    { title: { ...movie, isAnime: true }, season: null, episode: null },
  ],
  ["Filme", { title: { ...movie, year: null }, season: null, episode: null }],
  ["Série, T5 E9", { title, season: 5, episode: 9 }],
  [
    "Anime, T1 E1",
    { title: { ...title, isAnime: true }, season: 1, episode: 1 },
  ],
  ["Série", { title, season: null, episode: null }],
])("appearance: %s", (text, appearance) => {
  expect(describeAppearance(appearance)).toBe(text);
});

test("a title always shows its year, when known", () => {
  expect(describeTitle(title)).toBe("Série, 1994");
  expect(describeTitle({ ...title, year: null })).toBe("Série");
});
