"use client";

import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { readNow } from "@/lib/api/browser";
import { describeTitle } from "@/features/title";
import type { components } from "@/lib/api/schema";
import { EditForm, useEditForm } from "../edit-form";
import { Field, LongTextField, TextField } from "../fields";
import { optionalText, textOf } from "../form-data";
import { ItemPicker } from "../item-picker";
import { formatClock, parseClock } from "./clock";
import { Verification, versionOfScene } from "./verification";

type Schemas = components["schemas"];
type Scene = Schemas["AdminAppearance"];

export function SceneForm({
  dishId,
  scene,
}: {
  dishId: string;
  scene?: Scene;
}) {
  return (
    <EditForm<Schemas["AdminDish"]>
      path={
        scene
          ? `/admin/appearances/${scene.id}`
          : `/admin/dishes/${dishId}/appearances`
      }
      version={scene?.version}
      submitLabel={scene ? "Salvar cena" : "Adicionar"}
      savedText={scene ? "Salvo." : "Cena adicionada."}
      savedVersion={(dish) => versionOfScene(dish, scene?.id)}
      above={scene && <Verification scene={scene} />}
      read={readScene}
    >
      <Place scene={scene} />
      <LongTextField
        name="scene"
        label="O que acontece (opcional)"
        defaultValue={scene?.scene ?? ""}
        maxLength={1000}
        hint="Texto próprio e curto. Começa fechado no site, com aviso de spoiler."
        rule="Use até 1000 letras."
      />
      <TextField
        name="mediaVersion"
        label="Versão do vídeo (opcional)"
        defaultValue={scene?.mediaVersion ?? ""}
        maxLength={100}
        hint="Em que o minuto foi visto, como “Blu-ray, versão estendida”."
        rule="Use até 100 letras."
      />
      <TextField
        name="startsAtSeconds"
        label="Minuto em que começa (opcional)"
        defaultValue={
          scene?.startsAtSeconds == null
            ? ""
            : formatClock(scene.startsAtSeconds)
        }
        autoComplete="off"
        hint="Como 62:30 ou 1:02:30. Só vai para o site depois de conferido."
        rule="Use minutos e segundos, como 62:30, ou horas, como 1:02:30."
      />
      {scene?.timingStatus === "Verified" && (
        <p className="text-muted">
          Mudar a obra, o episódio, a versão ou o minuto desfaz a conferência.
        </p>
      )}
    </EditForm>
  );
}

function readScene(data: FormData) {
  const titleId = textOf(data, "titleId");
  const time = textOf(data, "startsAtSeconds");
  const startsAtSeconds = time ? parseClock(time) : null;
  const invalid = [
    ...(titleId ? [] : ["titleId"]),
    ...(time && startsAtSeconds === null ? ["startsAtSeconds"] : []),
  ];
  if (invalid.length > 0) return { invalid };
  return {
    body: {
      titleId,
      episodeId: optionalText(data, "episodeId"),
      scene: optionalText(data, "scene"),
      mediaVersion: optionalText(data, "mediaVersion"),
      startsAtSeconds,
    } satisfies Schemas["AppearanceInput"],
  };
}

/** Title and, in a series, the episode. */
function Place({ scene }: { scene?: Scene }) {
  const { touch } = useEditForm();
  const [title, setTitle] = useState(
    scene ? { id: scene.titleId, name: scene.titleName } : null,
  );
  const [episodeId, setEpisodeId] = useState(scene?.episodeId ?? "");
  const [attempt, setAttempt] = useState(0);
  const [loaded, setLoaded] = useState<{
    key: string;
    title: Schemas["AdminTitle"] | null;
  }>();
  const titleId = title?.id;
  const key = `${titleId}:${attempt}`;

  useEffect(() => {
    if (!titleId) return;
    const reading = new AbortController();
    readNow<Schemas["AdminTitle"]>(
      `/admin/titles/${titleId}`,
      reading.signal,
    ).then((answer) => {
      if (!reading.signal.aborted) setLoaded({ key, title: answer });
    });
    return () => reading.abort();
  }, [titleId, key]);

  const current = loaded?.key === key ? loaded : undefined;
  const episodes = current?.title?.episodes ?? [];
  return (
    <>
      <ItemPicker<Schemas["AdminTitleItem"]>
        name="titleId"
        label="Obra"
        rule="Busque e escolha a obra."
        refusedChoice="Esta obra não pode ser usada. Ela pode ter sido apagada. Escolha outra."
        describe={describeTitle}
        selectedDetail={current?.title ? describeTitle(current.title) : ""}
        path="/admin/titles"
        selected={title}
        onSelect={(item) => {
          setTitle(item);
          setEpisodeId("");
        }}
      />
      <input type="hidden" name="episodeId" value={episodeId} />
      {title && !current && <p role="status">Carregando os episódios…</p>}
      {current && !current.title && (
        <div role="alert" className="flex flex-col items-start gap-2">
          <p>Não foi possível carregar os episódios. O escolhido não mudou.</p>
          <Button
            variant="secondary"
            onClick={() => setAttempt((count) => count + 1)}
          >
            Tentar de novo
          </Button>
        </div>
      )}
      {current?.title?.type === "Series" && (
        <Field
          name="episodeId"
          label="Episódio"
          hint={
            episodes.length === 0
              ? "Esta série ainda não tem episódios. Eles são criados na página da obra."
              : "Só com fonte conferida."
          }
          rule="Escolha um episódio desta obra."
        >
          {(control) => (
            <select
              {...control}
              value={episodeId}
              onChange={(event) => {
                setEpisodeId(event.target.value);
                touch();
              }}
              className="min-h-12 w-full rounded-control border-2 border-control bg-canvas px-3.5 text-ink"
            >
              <option value="">Não confirmado</option>
              {episodes.map((episode) => (
                <option key={episode.id} value={episode.id}>
                  T{episode.season} E{episode.number}
                </option>
              ))}
            </select>
          )}
        </Field>
      )}
    </>
  );
}
