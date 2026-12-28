"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { DishIllustration, illustrationKeys } from "@/features/dish";
import type { components } from "@/lib/api/schema";
import { EditForm } from "../edit-form";
import { ChoiceField, LongTextField, SelectField } from "../fields";
import { optionalText, textOf } from "../form-data";
import { NameAndSlug } from "../name-and-slug";

type Schemas = components["schemas"];

/** Without a dish, it creates one. */
export function DishForm({ dish }: { dish?: Schemas["AdminDish"] }) {
  const router = useRouter();
  return (
    <EditForm<Schemas["AdminDish"]>
      path={dish ? `/admin/dishes/${dish.id}` : "/admin/dishes"}
      version={dish?.version}
      savedVersion={(saved) => saved.version}
      takenField="slug"
      submitLabel={dish ? "Salvar" : "Criar prato"}
      onSaved={
        dish ? undefined : ({ id }) => router.push(`/admin/pratos/${id}`)
      }
      read={(data) => ({
        body: {
          name: textOf(data, "name"),
          slug: textOf(data, "slug"),
          category: textOf(data, "category") as Schemas["DishCategory"],
          illustration: textOf(data, "illustration"),
          searchTerms: optionalText(data, "searchTerms"),
        } satisfies Schemas["DishInput"],
      })}
    >
      <NameAndSlug
        name={dish?.name}
        slug={dish?.slug}
        locked={dish?.isVisible}
      />
      <ChoiceField
        name="category"
        label="Tipo"
        options={[
          { value: "Food", label: "Comida" },
          { value: "Drink", label: "Bebida" },
        ]}
        defaultValue={dish?.category}
        rule="Escolha comida ou bebida."
      />
      <IllustrationField current={dish?.illustration} />
      <LongTextField
        name="searchTerms"
        label="Outras palavras para a busca (opcional)"
        defaultValue={dish?.searchTerms ?? ""}
        maxLength={500}
        hint="Ajudam a achar o prato e nunca aparecem no site."
        rule="Use até 500 letras."
      />
    </EditForm>
  );
}

const GENERIC = "generic";

function IllustrationField({ current = GENERIC }: { current?: string }) {
  const [key, setKey] = useState(current);
  // A key that this version of the site does not know stays as it is.
  const keys = [...new Set([...illustrationKeys, current])];
  return (
    <div className="flex flex-col gap-3">
      <SelectField
        name="illustration"
        label="Ilustração"
        value={key}
        onChange={(event) => setKey(event.target.value)}
        rule="Escolha uma das ilustrações."
      >
        {keys.map((option) => (
          <option key={option} value={option}>
            {option === GENERIC ? "genérica" : option.replaceAll("-", " ")}
          </option>
        ))}
      </SelectField>
      <div className="self-start rounded-card bg-dish-yellow p-3">
        <DishIllustration illustration={key} className="h-28 w-auto" />
      </div>
    </div>
  );
}
