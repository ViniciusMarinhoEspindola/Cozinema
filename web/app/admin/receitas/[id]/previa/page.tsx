import type { Metadata } from "next";
import Link from "next/link";
import { ButtonLink } from "@/components/ui/button";
import { Panel } from "@/components/ui/panel";
import { signInHref } from "@/features/account";
import {
  AdminContent,
  AdminProblem,
  ConfirmAction,
  ItemPage,
  missingToPublish,
  NoScene,
} from "@/features/admin";
import { RecipeBody } from "@/features/recipe";
import { getAdminItem } from "@/lib/api/client";

export const metadata: Metadata = { title: "Prévia da receita" };

export default function Page({
  params,
}: PageProps<"/admin/receitas/[id]/previa">) {
  return (
    <AdminContent>
      <Content params={params} />
    </AdminContent>
  );
}

/** What is published is the version on this page. If the draft changed after it, the API refuses. */
async function Content({
  params,
}: Pick<PageProps<"/admin/receitas/[id]/previa">, "params">) {
  const { id } = await params;
  const result = await getAdminItem("recipes", id);
  const recipePath = `/admin/receitas/${id}`;
  const path = `${recipePath}/previa`;
  if (result.status === "unavailable" || result.status === "signed-out")
    return (
      <ItemPage key={id} signIn={signInHref(path)} problem={result.status} />
    );
  if (result.status !== "ok")
    return <AdminProblem status={result.status} path={path} />;

  const { dish, draft, published } = result.data;
  if (!draft)
    return (
      <ItemPage key={id} signIn={signInHref(path)}>
        <Panel>
          <h1 className="text-3xl">Nada para publicar</h1>
          <p>
            Esta receita não tem rascunho. Ele pode já ter sido publicado ou
            descartado.
          </p>
          <ButtonLink href={recipePath}>Ir para a receita</ButtonLink>
        </Panel>
      </ItemPage>
    );

  const { content } = draft;
  const missing = missingToPublish(content);
  return (
    <ItemPage key={id} signIn={signInHref(path)}>
      <Link
        href={recipePath}
        className="inline-flex min-h-11 items-center underline underline-offset-4"
      >
        Voltar para a edição
      </Link>
      <p className="font-bold text-accent">Prévia: ainda não está no site</p>
      <p>{dish.name}</p>
      <h1 className="mb-3 text-4xl">{content.name}</h1>
      <div className="flex flex-col gap-6">
        {content.description && <p>{content.description}</p>}
        <RecipeBody recipe={content} />
        <section className="flex flex-col items-start gap-4">
          <h2 className="text-2xl">Publicar</h2>
          {!dish.hasScene && <NoScene dishId={dish.id} />}
          {missing ? (
            <p>Para publicar, falta ao menos {missing}.</p>
          ) : (
            <ConfirmAction
              method="POST"
              item={`/admin/recipes/${id}`}
              action="/publish"
              version={draft.version}
              variant="primary"
              label="Publicar"
              title="Publicar esta versão?"
              confirmLabel="Publicar"
              cancelLabel="Ainda não"
              refusals={{
                edit_conflict:
                  "O rascunho mudou depois desta prévia, e nada foi publicado. Confira a versão nova antes de publicar.",
              }}
              goTo={recipePath}
            >
              <p>
                {published
                  ? "Ela substitui a que está no ar. O link continua o mesmo."
                  : "Ela passa a aparecer no site como nesta prévia."}
              </p>
            </ConfirmAction>
          )}
        </section>
      </div>
    </ItemPage>
  );
}
