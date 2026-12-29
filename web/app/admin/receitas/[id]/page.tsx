import type { Metadata } from "next";
import Link from "next/link";
import { ButtonLink } from "@/components/ui/button";
import { signInHref } from "@/features/account";
import {
  AdminContent,
  AdminProblem,
  ConfirmAction,
  ItemPage,
  NoScene,
  RecipeForm,
  RecipeStatus,
  SiteLink,
} from "@/features/admin";
import { RecipeBody } from "@/features/recipe";
import { getAdminItem } from "@/lib/api/client";

export async function generateMetadata({
  params,
}: PageProps<"/admin/receitas/[id]">): Promise<Metadata> {
  const result = await getAdminItem("recipes", (await params).id);
  if (result.status !== "ok") return {};
  const { draft, published, dish } = result.data;
  return { title: `${dish.name}: ${(draft?.content ?? published)?.name}` };
}

export default function Page({ params }: PageProps<"/admin/receitas/[id]">) {
  return (
    <AdminContent>
      <Content params={params} />
    </AdminContent>
  );
}

async function Content({
  params,
}: Pick<PageProps<"/admin/receitas/[id]">, "params">) {
  const { id } = await params;
  const result = await getAdminItem("recipes", id);
  const path = `/admin/receitas/${id}`;
  if (result.status === "unavailable" || result.status === "signed-out")
    return (
      <ItemPage key={id} signIn={signInHref(path)} problem={result.status} />
    );
  if (result.status !== "ok")
    return <AdminProblem status={result.status} path={path} />;

  const recipe = result.data;
  const { dish, draft, published } = recipe;
  return (
    <ItemPage key={id} signIn={signInHref(path)}>
      <Link
        href={`/admin/pratos/${dish.id}`}
        className="inline-flex min-h-11 items-center underline underline-offset-4"
      >
        {dish.name}
      </Link>
      <h1 className="mb-3 text-4xl">{(draft?.content ?? published)?.name}</h1>
      <RecipeStatus recipe={recipe} />
      {!dish.hasScene && <NoScene dishId={dish.id} />}
      {recipe.status === "Published" && dish.hasScene && (
        <SiteLink href={`/receitas/${id}`} />
      )}
      {draft ? (
        <>
          <RecipeForm recipe={{ id, draft }} />
          <section className="mt-10 flex flex-col items-start gap-4">
            <h2 className="text-2xl">Publicar ou descartar</h2>
            <p>A prévia mostra o rascunho que está salvo.</p>
            <ButtonLink href={`${path}/previa`}>
              Ver a prévia para publicar
            </ButtonLink>
            <ConfirmAction
              method="DELETE"
              item={`/admin/recipes/${id}/draft`}
              version={draft.version}
              label="Descartar rascunho"
              title="Descartar o rascunho?"
              confirmLabel="Descartar"
              goTo={published ? undefined : "/admin/receitas"}
            >
              <p>
                {published
                  ? "As mudanças não publicadas serão perdidas. O que está no site não muda."
                  : "Esta receita nunca foi publicada, então deixa de existir."}
              </p>
            </ConfirmAction>
          </section>
        </>
      ) : (
        published && (
          <div className="flex flex-col gap-6">
            {published.description && <p>{published.description}</p>}
            <RecipeBody recipe={published} />
            {recipe.status === "Published" && (
              <ConfirmAction
                method="POST"
                item={`/admin/recipes/${id}`}
                action="/archive"
                version={recipe.version}
                label="Arquivar receita"
                title="Arquivar a receita?"
                confirmLabel="Arquivar"
                refusals={{
                  invalid_state:
                    "Não dá para arquivar agora. Se houver mudanças não publicadas, publique ou descarte antes.",
                }}
              >
                <p>
                  Ela sai do site, e o link dela deixa de funcionar. Não dá para
                  desfazer.
                </p>
              </ConfirmAction>
            )}
          </div>
        )
      )}
    </ItemPage>
  );
}
