import type { Metadata } from "next";
import {
  AdminContent,
  AdminProblem,
  ConfirmAction,
  ItemPage,
  DishForm,
  SceneList,
  SiteLink,
} from "@/features/admin";
import { getAdminItem } from "@/lib/api/client";

export async function generateMetadata({
  params,
}: PageProps<"/admin/pratos/[id]">): Promise<Metadata> {
  const result = await getAdminItem("dishes", (await params).id);
  return result.status === "ok" ? { title: result.data.name } : {};
}

export default function Page({ params }: PageProps<"/admin/pratos/[id]">) {
  return (
    <AdminContent>
      <Content params={params} />
    </AdminContent>
  );
}

async function Content({
  params,
}: Pick<PageProps<"/admin/pratos/[id]">, "params">) {
  const { id } = await params;
  const result = await getAdminItem("dishes", id);
  if (result.status === "unavailable")
    return <ItemPage key={id}>{null}</ItemPage>;
  if (result.status !== "ok")
    return <AdminProblem status={result.status} path={`/admin/pratos/${id}`} />;

  const dish = result.data;
  return (
    <ItemPage key={id}>
      <h1 className="mb-5 text-4xl">{dish.name}</h1>
      {dish.isVisible && <SiteLink href={`/pratos/${dish.slug}`} />}
      <DishForm dish={dish} />
      <SceneList dish={dish} />
      <section className="mt-10">
        <ConfirmAction
          method="DELETE"
          item={`/admin/dishes/${dish.id}`}
          version={dish.version}
          label="Apagar prato"
          title={`Apagar “${dish.name}”?`}
          confirmLabel="Apagar"
          refusals={{ in_use: "Não dá para apagar: o prato tem receitas." }}
          goTo="/admin/pratos"
        >
          <p>Não dá para desfazer.</p>
        </ConfirmAction>
      </section>
    </ItemPage>
  );
}
