"use client";

import { useRouter } from "next/navigation";
import type { components } from "@/lib/api/schema";
import { EditForm } from "../edit-form";
import { CheckField, ChoiceField, TextField } from "../fields";
import { optionalNumber, optionalText, textOf } from "../form-data";
import { NameAndSlug } from "../name-and-slug";

type Schemas = components["schemas"];

/** Without a title, it creates one. */
export function TitleForm({ title }: { title?: Schemas["AdminTitle"] }) {
  const router = useRouter();
  return (
    <EditForm<Schemas["AdminTitle"]>
      path={title ? `/admin/titles/${title.id}` : "/admin/titles"}
      version={title?.version}
      savedVersion={(saved) => saved.version}
      takenField="slug"
      submitLabel={title ? "Salvar" : "Criar obra"}
      onSaved={
        title ? undefined : ({ id }) => router.push(`/admin/obras/${id}`)
      }
      read={(data) => ({
        body: {
          name: textOf(data, "name"),
          slug: textOf(data, "slug"),
          originalName: optionalText(data, "originalName"),
          type: textOf(data, "type") as Schemas["TitleType"],
          isAnime: data.has("isAnime"),
          year: optionalNumber(data, "year"),
        } satisfies Schemas["TitleInput"],
      })}
    >
      <NameAndSlug
        name={title?.name}
        slug={title?.slug}
        locked={title?.isVisible}
      />
      <TextField
        name="originalName"
        label="Nome original (opcional)"
        defaultValue={title?.originalName ?? ""}
        maxLength={200}
        rule="Use até 200 letras."
      />
      <ChoiceField
        name="type"
        label="Tipo"
        options={[
          { value: "Movie", label: "Filme" },
          { value: "Series", label: "Série" },
        ]}
        defaultValue={title?.type}
        rule="Escolha filme ou série."
        refused="Uma série com episódios não pode virar filme."
      />
      <CheckField
        name="isAnime"
        label="É anime"
        defaultChecked={title?.isAnime ?? false}
      />
      <TextField
        name="year"
        label="Ano (opcional)"
        type="number"
        inputMode="numeric"
        min={1888}
        max={9999}
        defaultValue={title?.year ?? ""}
        hint="Só com fonte conferida. Na dúvida, deixe vazio."
        rule="Use um ano a partir de 1888, ou deixe vazio."
      />
    </EditForm>
  );
}
