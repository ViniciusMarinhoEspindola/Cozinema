"use client";

import { useRef } from "react";
import { TextField } from "./fields";
import { slugFor } from "./form-data";

/** The address is suggested from the name, and does not change after the item is on the site. */
export function NameAndSlug({
  name = "",
  slug = "",
  locked = false,
}: {
  name?: string;
  slug?: string;
  locked?: boolean;
}) {
  const slugWrapper = useRef<HTMLDivElement>(null);
  return (
    <>
      <TextField
        name="name"
        label="Nome"
        defaultValue={name}
        required
        maxLength={200}
        rule="Preencha o nome, com até 200 letras."
        onBlur={(event) => {
          const field = slugWrapper.current?.querySelector("input");
          if (field && !field.value) field.value = slugFor(event.target.value);
        }}
      />
      <div ref={slugWrapper}>
        <TextField
          // When it locks, it goes back to the saved address: another one could not be saved or undone.
          key={locked ? "locked" : "free"}
          name="slug"
          label="Endereço"
          defaultValue={slug}
          readOnly={locked}
          required
          maxLength={100}
          pattern="[a-z0-9]+(-[a-z0-9]+)*"
          autoCapitalize="none"
          spellCheck={false}
          hint={
            locked
              ? "Não muda enquanto está no site, para não quebrar links."
              : "Aparece no link da página, como em “sopa-de-pedra”."
          }
          rule="Use letras minúsculas sem acento, números e hífens entre as palavras."
          refused="O endereço não muda enquanto está no site."
          taken="Este endereço já é usado por outro item."
        />
      </div>
    </>
  );
}
