import type { components } from "@/lib/api/schema";
import { ConfirmAction } from "../confirm-action";
import { Disclosure } from "../disclosure";
import { formatClock } from "../clock";
import { SceneForm } from "./scene-form";
import { Verification } from "./verification";

type AdminDish = components["schemas"]["AdminDish"];
type Scene = AdminDish["appearances"][number];

export function SceneList({ dish }: { dish: AdminDish }) {
  return (
    <section className="mt-10 flex flex-col gap-3">
      <h2 className="text-2xl">Cenas</h2>
      {dish.appearances.length === 0 && (
        <p className="text-muted">
          Sem uma cena, o prato fica fora do site, mesmo com receita publicada.
        </p>
      )}
      {dish.appearances.map((scene) => (
        <Disclosure
          key={scene.id}
          summary={
            <>
              {describePlace(scene)}{" "}
              <span className="font-normal text-muted">
                {describeTiming(scene)}
              </span>
            </>
          }
        >
          <Verification scene={scene} />
          <SceneForm dishId={dish.id} scene={scene} />
          <ConfirmAction
            method="DELETE"
            item={`/admin/appearances/${scene.id}`}
            version={scene.version}
            label="Apagar cena"
            title="Apagar a cena?"
            confirmLabel="Apagar"
            refusals={{
              in_use:
                "Não dá para apagar: é a única cena de um prato que está no site.",
            }}
          >
            <p>{describePlace(scene)}. Não dá para desfazer.</p>
          </ConfirmAction>
        </Disclosure>
      ))}
      <Disclosure summary="Adicionar cena">
        <SceneForm dishId={dish.id} />
      </Disclosure>
    </section>
  );
}

export function describePlace({
  titleName,
  season,
  episode,
}: Pick<Scene, "titleName" | "season" | "episode">): string {
  return season === null || episode === null
    ? titleName
    : `${titleName}, T${season} E${episode}`;
}

// The same time zone in the server and in the browser.
const day = new Intl.DateTimeFormat("pt-BR", {
  dateStyle: "short",
  timeZone: "America/Sao_Paulo",
});

export function describeTiming({
  startsAtSeconds,
  verifiedAt,
}: Pick<Scene, "startsAtSeconds" | "verifiedAt">): string {
  if (startsAtSeconds === null) return "Sem minuto";
  const time = formatClock(startsAtSeconds);
  return verifiedAt === null
    ? `${time}, falta conferir`
    : `${time}, conferido em ${day.format(new Date(verifiedAt))}`;
}
