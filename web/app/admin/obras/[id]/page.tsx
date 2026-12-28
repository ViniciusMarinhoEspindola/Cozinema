import type { Metadata } from "next";
import {
  AdminContent,
  AdminProblem,
  ConfirmAction,
  ItemPage,
  Episodes,
  SiteLink,
  TitleForm,
} from "@/features/admin";
import { getAdminItem } from "@/lib/api/client";

export async function generateMetadata({
  params,
}: PageProps<"/admin/obras/[id]">): Promise<Metadata> {
  const result = await getAdminItem("titles", (await params).id);
  return result.status === "ok" ? { title: result.data.name } : {};
}

export default function Page({ params }: PageProps<"/admin/obras/[id]">) {
  return (
    <AdminContent>
      <Content params={params} />
    </AdminContent>
  );
}

async function Content({
  params,
}: Pick<PageProps<"/admin/obras/[id]">, "params">) {
  const { id } = await params;
  const result = await getAdminItem("titles", id);
  if (result.status === "unavailable")
    return <ItemPage key={id}>{null}</ItemPage>;
  if (result.status !== "ok")
    return <AdminProblem status={result.status} path={`/admin/obras/${id}`} />;

  const title = result.data;
  return (
    <ItemPage key={id}>
      <h1 className="mb-5 text-4xl">{title.name}</h1>
      {title.isVisible && <SiteLink href={`/obras/${title.slug}`} />}
      <TitleForm title={title} />
      {title.type === "Series" && <Episodes title={title} />}
      <section className="mt-10">
        <ConfirmAction
          method="DELETE"
          item={`/admin/titles/${title.id}`}
          version={title.version}
          label="Apagar obra"
          title={`Apagar “${title.name}”?`}
          confirmLabel="Apagar"
          refusals={{
            in_use: "Não dá para apagar: a obra tem episódios ou cenas.",
          }}
          goTo="/admin/obras"
        >
          <p>Não dá para desfazer.</p>
        </ConfirmAction>
      </section>
    </ItemPage>
  );
}
