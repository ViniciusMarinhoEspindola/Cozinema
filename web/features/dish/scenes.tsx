import Link from "next/link";
import { describeAppearance } from "@/features/title";
import type { components } from "@/lib/api/schema";

type Appearance = components["schemas"]["AppearanceDetails"];

/** Where the dish appears. The scene may have a spoiler, so it starts closed. */
export function Scenes({ appearances }: { appearances: Appearance[] }) {
  return (
    <ul className="flex flex-col gap-3">
      {appearances.map((appearance, index) => (
        <li key={index}>
          <p>
            <Link
              href={`/obras/${appearance.title.slug}`}
              className="inline-flex min-h-11 items-center font-bold underline underline-offset-4"
            >
              {appearance.title.name}
            </Link>{" "}
            {describeAppearance(appearance)}
          </p>
          {appearance.scene && (
            <details className="rounded-control bg-white/50 px-4">
              <summary className="cursor-pointer py-3 font-bold">
                Mostrar a cena (contém spoiler)
              </summary>
              <p className="pb-4">{appearance.scene}</p>
            </details>
          )}
        </li>
      ))}
    </ul>
  );
}
