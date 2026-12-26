/** "47 min" or, from one hour on, also as a video player shows it: "62 min (1h02)". */
function formatVideoTime(minutes: number): string {
  if (minutes < 60) return `${minutes} min`;
  return `${minutes} min (${Math.floor(minutes / 60)}h${String(minutes % 60).padStart(2, "0")})`;
}

export function describeSceneTime(sceneSeconds: number): string {
  return `A comida aparece aos ${formatVideoTime(Math.floor(sceneSeconds / 60))}`;
}

/** Rounds to the minute before, so the food is never late for the scene. */
export function describeWhenToStart(
  sceneSeconds: number,
  recipeMinutes: number,
): string {
  const start = Math.floor(sceneSeconds / 60 - recipeMinutes);
  if (start > 0)
    return `Dê o play e comece a cozinhar aos ${formatVideoTime(start)}`;
  if (start === 0) return "Dê o play e comece a cozinhar na mesma hora";
  return `Comece a cozinhar ${-start} min antes do play`;
}
