import type { components } from "@/lib/api/schema";

type Schemas = components["schemas"];

const statusLabels: Record<Schemas["RecipeStatus"], string> = {
  Draft: "Nunca publicada",
  Pending: "Em análise",
  Published: "Publicada",
  Rejected: "Recusada",
  Archived: "Arquivada",
};

// The same time zone in the server and in the browser.
const moment = new Intl.DateTimeFormat("pt-BR", {
  dateStyle: "short",
  timeStyle: "short",
  timeZone: "America/Sao_Paulo",
});

export function formatEdit(editedAt: string): string {
  return moment.format(new Date(editedAt)).replace(",", " às");
}

/** Its dish and what is missing to be done. */
export function describeRecipe({
  dishName,
  status,
  draftEditedAt,
}: Pick<
  Schemas["AdminRecipeItem"],
  "dishName" | "status" | "draftEditedAt"
>): string {
  const pending =
    status === "Published" && draftEditedAt !== null
      ? ", com mudanças não publicadas"
      : "";
  return `${dishName} · ${statusLabels[status]}${pending}`;
}

export function describeStatus({
  status,
  draft,
}: Pick<Schemas["AdminRecipe"], "status" | "draft">): string {
  const edited = draft && `Última edição em ${formatEdit(draft.editedAt)}.`;
  if (status === "Published") {
    return draft
      ? `Publicada, com mudanças não publicadas. O site continua com a versão anterior. ${edited}`
      : "Publicada, sem mudanças pendentes.";
  }
  return [`${statusLabels[status]}.`, edited].filter(Boolean).join(" ");
}

/** What the API requires to publish. */
export function missingToPublish({
  ingredients,
  steps,
}: Pick<Schemas["AdminRecipeContent"], "ingredients" | "steps">):
  string | null {
  const missing = [
    ingredients.length === 0 && "um ingrediente",
    steps.length === 0 && "um passo",
  ].filter(Boolean);
  return missing.length > 0 ? missing.join(" e ") : null;
}
