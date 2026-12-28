"use client";

import type { components } from "@/lib/api/schema";
import { EditForm } from "../edit-form";
import { TextField } from "../fields";
import { textOf } from "../form-data";

type Schemas = components["schemas"];

export function EpisodeForm({
  titleId,
  episode,
}: {
  titleId: string;
  episode?: Schemas["AdminEpisode"];
}) {
  return (
    <EditForm
      path={
        episode
          ? `/admin/episodes/${episode.id}`
          : `/admin/titles/${titleId}/episodes`
      }
      version={episode?.version}
      takenField="number"
      submitLabel={episode ? "Salvar episódio" : "Adicionar"}
      savedText={episode ? "Salvo." : "Episódio adicionado."}
      read={(data) => ({
        body: {
          season: Number(textOf(data, "season")),
          number: Number(textOf(data, "number")),
        } satisfies Schemas["EpisodeInput"],
      })}
    >
      <TextField
        name="season"
        label="Temporada"
        type="number"
        inputMode="numeric"
        required
        min={1}
        max={9999}
        defaultValue={episode?.season ?? ""}
        rule="Use um número a partir de 1."
      />
      <TextField
        name="number"
        label="Episódio"
        type="number"
        inputMode="numeric"
        required
        min={1}
        max={9999}
        defaultValue={episode?.number ?? ""}
        rule="Use um número a partir de 1."
        taken="Esta temporada já tem este episódio."
      />
    </EditForm>
  );
}
