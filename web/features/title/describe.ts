import type { components } from "@/lib/api/schema";

type TitleSummary = components["schemas"]["TitleSummary"];

/** "Filme", "Série" or, in a series only, "Anime". */
function kindOf(title: Pick<TitleSummary, "type" | "isAnime">) {
  if (title.type === "Movie") return "Filme";
  return title.isAnime ? "Anime" : "Série";
}

export function describeTitle(
  title: Pick<TitleSummary, "type" | "isAnime" | "year">,
) {
  return title.year === null
    ? kindOf(title)
    : `${kindOf(title)}, ${title.year}`;
}

/** Where the dish appears: the year of a movie or the episode of a series. */
export function describeAppearance({
  title,
  season,
  episode,
}: {
  title: TitleSummary;
  season: number | null;
  episode: number | null;
}) {
  if (title.type === "Movie") return describeTitle(title);
  const parts = [
    season !== null && `T${season}`,
    episode !== null && `E${episode}`,
  ];
  const where = parts.filter(Boolean).join(" ");
  return where ? `${kindOf(title)}, ${where}` : kindOf(title);
}
