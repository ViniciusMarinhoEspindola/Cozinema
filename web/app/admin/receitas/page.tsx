import type { Metadata } from "next";
import { ChipLink } from "@/components/ui/chip-link";
import {
  AdminContent,
  AdminProblem,
  describeRecipe,
  DRAFTS_PARAM,
  ItemList,
  type ListAddress,
  listHref,
  parseListAddress,
} from "@/features/admin";
import { listAdminItems, listOpenDrafts } from "@/lib/api/client";
import { firstValue } from "@/lib/page-param";

export const metadata: Metadata = { title: "Receitas" };

const PATH = "/admin/receitas";

export default function Page({ searchParams }: PageProps<"/admin/receitas">) {
  return (
    <AdminContent>
      <List searchParams={searchParams} />
    </AdminContent>
  );
}

async function List({
  searchParams,
}: Pick<PageProps<"/admin/receitas">, "searchParams">) {
  const params = await searchParams;
  const { q, page } = parseListAddress(params);
  const drafts = firstValue(params[DRAFTS_PARAM.name]) === DRAFTS_PARAM.value;
  const address: ListAddress = { q, page, drafts };
  const result = drafts
    ? await listOpenDrafts({ q, page })
    : await listAdminItems("recipes", { q, page });
  if (result.status !== "ok")
    return (
      <AdminProblem status={result.status} path={listHref(PATH, address)} />
    );
  return (
    <ItemList
      title="Receitas"
      path={PATH}
      newItem={{ href: `${PATH}/nova`, label: "Nova receita" }}
      filters={
        <nav aria-label="Filtro" className="mb-5 flex flex-wrap gap-2">
          <ChipLink href={listHref(PATH, { q, page: 1 })} selected={!drafts}>
            Todas
          </ChipLink>
          <ChipLink
            href={listHref(PATH, { q, page: 1, drafts: true })}
            selected={drafts}
          >
            Com rascunho
          </ChipLink>
        </nav>
      }
      address={address}
      list={result.data}
      describe={describeRecipe}
    />
  );
}
