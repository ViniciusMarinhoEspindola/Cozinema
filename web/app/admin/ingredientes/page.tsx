import type { Metadata } from "next";
import {
  AdminContent,
  AdminProblem,
  ItemList,
  parseListAddress,
} from "@/features/admin";
import { listAdminItems } from "@/lib/api/client";

export const metadata: Metadata = { title: "Ingredientes" };

const PATH = "/admin/ingredientes";

export default function Page({
  searchParams,
}: PageProps<"/admin/ingredientes">) {
  return (
    <AdminContent>
      <List searchParams={searchParams} />
    </AdminContent>
  );
}

async function List({
  searchParams,
}: Pick<PageProps<"/admin/ingredientes">, "searchParams">) {
  const address = parseListAddress(await searchParams);
  const result = await listAdminItems("ingredients", address);
  if (result.status !== "ok")
    return <AdminProblem status={result.status} path={PATH} />;
  return (
    <ItemList
      title="Ingredientes"
      path={PATH}
      newItem={{ href: "/admin/ingredientes/novo", label: "Novo ingrediente" }}
      address={address}
      list={result.data}
      describe={(ingredient) =>
        ingredient.allergensReviewed
          ? "Alérgenos conferidos"
          : "Falta conferir os alérgenos"
      }
    />
  );
}
