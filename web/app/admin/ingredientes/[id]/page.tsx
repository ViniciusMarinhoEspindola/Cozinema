import type { Metadata } from "next";
import { signInHref } from "@/features/account";
import {
  AdminContent,
  AdminProblem,
  ConfirmAction,
  ItemPage,
  IngredientForm,
} from "@/features/admin";
import { getAdminItem } from "@/lib/api/client";

export async function generateMetadata({
  params,
}: PageProps<"/admin/ingredientes/[id]">): Promise<Metadata> {
  const result = await getAdminItem("ingredients", (await params).id);
  return result.status === "ok" ? { title: result.data.name } : {};
}

export default function Page({
  params,
}: PageProps<"/admin/ingredientes/[id]">) {
  return (
    <AdminContent>
      <Content params={params} />
    </AdminContent>
  );
}

async function Content({
  params,
}: Pick<PageProps<"/admin/ingredientes/[id]">, "params">) {
  const { id } = await params;
  const result = await getAdminItem("ingredients", id);
  const path = `/admin/ingredientes/${id}`;
  if (result.status === "unavailable" || result.status === "signed-out")
    return (
      <ItemPage key={id} signIn={signInHref(path)} problem={result.status} />
    );
  if (result.status !== "ok")
    return <AdminProblem status={result.status} path={path} />;

  const ingredient = result.data;
  return (
    <ItemPage key={id} signIn={signInHref(path)}>
      <h1 className="mb-5 text-4xl">{ingredient.name}</h1>
      <IngredientForm ingredient={ingredient} />
      <section className="mt-10">
        <ConfirmAction
          method="DELETE"
          item={`/admin/ingredients/${ingredient.id}`}
          version={ingredient.version}
          label="Apagar ingrediente"
          title={`Apagar “${ingredient.name}”?`}
          confirmLabel="Apagar"
          refusals={{
            in_use:
              "Não dá para apagar: o ingrediente está em alguma receita ou rascunho.",
          }}
          goTo="/admin/ingredientes"
        >
          <p>Não dá para desfazer.</p>
        </ConfirmAction>
      </section>
    </ItemPage>
  );
}
