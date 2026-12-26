import { describeAppearance } from "@/features/title";
import type { components } from "@/lib/api/schema";
import { describeSceneTime, describeWhenToStart } from "./when-to-start";

type Appearance = components["schemas"]["AppearanceDetails"];

/** The API only sends a time that was checked. Without one, there is nothing to show. */
export function SceneTimes({
  appearances,
  recipeMinutes,
}: {
  appearances: Appearance[];
  recipeMinutes: number;
}) {
  const scenes = appearances.flatMap((appearance) =>
    typeof appearance.startsAtSeconds === "number"
      ? [{ ...appearance, startsAtSeconds: appearance.startsAtSeconds }]
      : [],
  );
  if (scenes.length === 0) return null;

  return (
    <section className="rounded-card bg-surface p-5">
      <h2 className="mb-3 text-2xl">Para comer junto com a cena</h2>
      <ul className="flex flex-col gap-4">
        {scenes.map((scene, index) => (
          <li key={index}>
            <p className="text-lg font-bold text-balance">
              {describeWhenToStart(scene.startsAtSeconds, recipeMinutes)}.
            </p>
            <p>{describeSceneTime(scene.startsAtSeconds)}.</p>
            <p className="text-sm text-muted">
              {scene.title.name}. {describeAppearance(scene)}
              {scene.mediaVersion && `. Versão: ${scene.mediaVersion}`}
            </p>
          </li>
        ))}
      </ul>
    </section>
  );
}
