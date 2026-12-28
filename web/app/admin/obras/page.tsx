import type { Metadata } from "next";
import {
  AdminContent,
  AdminProblem,
  ItemList,
  parseListAddress,
} from "@/features/admin";
import { describeTitle } from "@/features/title";
import { listAdminItems } from "@/lib/api/client";

export const metadata: Metadata = { title: "Obras" };

const PATH = "/admin/obras";

export default function Page({ searchParams }: PageProps<"/admin/obras">) {
  return (
    <AdminContent>
      <List searchParams={searchParams} />
    </AdminContent>
  );
}

async function List({
  searchParams,
}: Pick<PageProps<"/admin/obras">, "searchParams">) {
  const address = parseListAddress(await searchParams);
  const result = await listAdminItems("titles", address);
  if (result.status !== "ok")
    return <AdminProblem status={result.status} path={PATH} />;
  return (
    <ItemList
      title="Obras"
      path={PATH}
      newItem={{ href: "/admin/obras/nova", label: "Nova obra" }}
      address={address}
      list={result.data}
      describe={describeTitle}
    />
  );
}
