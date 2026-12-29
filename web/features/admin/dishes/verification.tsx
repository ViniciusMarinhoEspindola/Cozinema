"use client";

import type { components } from "@/lib/api/schema";
import { ConfirmAction } from "../confirm-action";
import { formatClock } from "../clock";

type Schemas = components["schemas"];

export function versionOfScene(dish: Schemas["AdminDish"], sceneId?: string) {
  return dish.appearances.find(({ id }) => id === sceneId)?.version;
}

/** Verifying is separate from filling in: it is about what is saved, and not about what is being typed. */
export function Verification({ scene }: { scene: Schemas["AdminAppearance"] }) {
  if (scene.timingStatus === "Verified") return null;
  if (scene.startsAtSeconds === null || scene.mediaVersion === null) {
    return (
      <p>
        Para conferir o minuto, preencha e salve o minuto e a versão do vídeo.
      </p>
    );
  }

  const time = formatClock(scene.startsAtSeconds);
  return (
    <ConfirmAction<Schemas["AdminDish"]>
      method="POST"
      item={`/admin/appearances/${scene.id}`}
      action="/verify-timing"
      onlyAsSeen
      version={scene.version}
      savedVersion={(dish) => versionOfScene(dish, scene.id)}
      label={`Conferir o minuto ${time}`}
      title={`A cena começa em ${time}?`}
      confirmLabel="Sim, conferi no vídeo"
      cancelLabel="Ainda não"
    >
      <p>
        Na versão “{scene.mediaVersion}”. Depois de conferido, o minuto aparece
        no site, e sua conta fica registrada como quem conferiu.
      </p>
    </ConfirmAction>
  );
}
