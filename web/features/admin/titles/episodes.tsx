import type { components } from "@/lib/api/schema";
import { ConfirmAction } from "../confirm-action";
import { Disclosure } from "../disclosure";
import { EpisodeForm } from "./episode-form";

type AdminTitle = components["schemas"]["AdminTitle"];

export function Episodes({ title }: { title: AdminTitle }) {
  return (
    <section className="mt-10 flex flex-col gap-3">
      <h2 className="text-2xl">Episódios</h2>
      <p className="text-muted">
        Só entram os que têm fonte conferida e aparecem em alguma cena.
      </p>
      {title.episodes.map((episode) => {
        const label = `T${episode.season} E${episode.number}`;
        return (
          <Disclosure key={episode.id} summary={label}>
            <EpisodeForm titleId={title.id} episode={episode} />
            <ConfirmAction
              method="DELETE"
              path={`/admin/episodes/${episode.id}`}
              version={episode.version}
              label={`Apagar ${label}`}
              title={`Apagar ${label}?`}
              confirmLabel="Apagar"
              refusals={{
                in_use: "Não dá para apagar: há cenas neste episódio.",
              }}
            >
              <p>Não dá para desfazer.</p>
            </ConfirmAction>
          </Disclosure>
        );
      })}
      <Disclosure summary="Adicionar episódio">
        <EpisodeForm titleId={title.id} />
      </Disclosure>
    </section>
  );
}
