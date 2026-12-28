"use client";

import { useRouter } from "next/navigation";
import { allergenLabels } from "@/features/recipe";
import type { components } from "@/lib/api/schema";
import { EditForm } from "../edit-form";
import { ChoiceField, ManyField, TextField } from "../fields";
import { textOf } from "../form-data";

type Schemas = components["schemas"];

const allergens = Object.entries(allergenLabels).map(([value, label]) => ({
  value: value as Schemas["Allergen"],
  label,
}));

/** Without an ingredient, it creates one. */
export function IngredientForm({
  ingredient,
}: {
  ingredient?: Schemas["AdminIngredient"];
}) {
  const router = useRouter();
  return (
    <EditForm<Schemas["AdminIngredient"]>
      path={
        ingredient
          ? `/admin/ingredients/${ingredient.id}`
          : "/admin/ingredients"
      }
      version={ingredient?.version}
      savedVersion={(saved) => saved.version}
      takenField="name"
      submitLabel={ingredient ? "Salvar" : "Criar ingrediente"}
      onSaved={
        ingredient
          ? undefined
          : ({ id }) => router.push(`/admin/ingredientes/${id}`)
      }
      read={(data) => ({
        body: {
          name: textOf(data, "name"),
          allergens: data.getAll("allergens") as Schemas["Allergen"][],
          allergensReviewed: data.get("allergensReviewed") === "yes",
        } satisfies Schemas["IngredientInput"],
      })}
    >
      <TextField
        name="name"
        label="Nome"
        defaultValue={ingredient?.name ?? ""}
        required
        maxLength={200}
        hint="Aparece nas receitas do jeito que for escrito aqui."
        rule="Preencha o nome, com até 200 letras."
        taken="Já existe um ingrediente com este nome."
      />
      <ManyField
        name="allergens"
        label="Contém"
        options={allergens}
        defaultValues={ingredient?.allergens ?? []}
        hint="Marque os que com certeza fazem parte do ingrediente."
        rule="Escolha só alérgenos da lista."
      />
      <ChoiceField
        name="allergensReviewed"
        label="A lista de alérgenos está completa?"
        options={[
          { value: "yes", label: "Sim, foi conferida" },
          { value: "no", label: "Não, pode haver outros" },
        ]}
        defaultValue={
          ingredient && (ingredient.allergensReviewed ? "yes" : "no")
        }
        hint="Produto que muda conforme a marca, como pão de forma, nunca está completo."
        rule="Responda se a lista foi conferida."
      />
    </EditForm>
  );
}
