import type { Metadata } from "next";
import {
  AdminContent,
  AdminProblem,
  ItemList,
  parseListAddress,
} from "@/features/admin";
import { listAdminItems } from "@/lib/api/client";

export const metadata: Metadata = { title: "Pratos" };

const PATH = "/admin/pratos";

export default function Page({ searchParams }: PageProps<"/admin/pratos">) {
  return (
    <AdminContent>
      <List searchParams={searchParams} />
    </AdminContent>
  );
}

async function List({
  searchParams,
}: Pick<PageProps<"/admin/pratos">, "searchParams">) {
  const address = parseListAddress(await searchParams);
  const result = await listAdminItems("dishes", address);
  if (result.status !== "ok")
    return <AdminProblem status={result.status} path={PATH} />;
  return (
    <ItemList
      title="Pratos"
      path={PATH}
      newItem={{ href: "/admin/pratos/novo", label: "Novo prato" }}
      address={address}
      list={result.data}
      describe={(dish) => (dish.isVisible ? "No site" : "Fora do site")}
    />
  );
}
