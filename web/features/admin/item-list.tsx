import Form from "next/form";
import Link from "next/link";
import type { ReactNode } from "react";
import { ButtonLink } from "@/components/ui/button";
import { Pagination } from "@/components/ui/pagination";
import { Panel } from "@/components/ui/panel";
import type { PagedList } from "@/lib/api/client";
import { firstValue, parsePage, type SearchParams } from "@/lib/page-param";

export type ListAddress = {
  q: string;
  page: number;
  /** Only recipes with changes that are not on the site. */
  drafts?: boolean;
};

export const DRAFTS_PARAM = { name: "rascunho", value: "sim" };

const MAX_TEXT = 100;

export function parseListAddress(params: SearchParams): ListAddress {
  return {
    q: firstValue(params.q).trim().slice(0, MAX_TEXT),
    page: parsePage(params.pagina),
  };
}

export function listHref(
  path: string,
  { q, page, drafts }: ListAddress,
): string {
  const params = new URLSearchParams();
  if (q) params.set("q", q);
  if (drafts) params.set(DRAFTS_PARAM.name, DRAFTS_PARAM.value);
  if (page > 1) params.set("pagina", String(page));
  return params.size > 0 ? `${path}?${params}` : path;
}

/** Search, items and pages of one kind of item. */
export function ItemList<T extends { id: string; name: string }>({
  title,
  path,
  newItem,
  filters,
  address,
  list,
  describe,
}: {
  title: string;
  path: string;
  newItem: { href: string; label: string };
  filters?: ReactNode;
  address: ListAddress;
  list: PagedList<T>;
  describe: (item: T) => ReactNode;
}) {
  return (
    <>
      <div className="mb-5 flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-4xl">{title}</h1>
        <ButtonLink href={newItem.href}>{newItem.label}</ButtonLink>
      </div>
      <Form action={path} role="search" className="mb-5 flex gap-2">
        <input
          // The field is not controlled: another search in the address needs a new one.
          key={address.q}
          type="search"
          name="q"
          defaultValue={address.q}
          maxLength={MAX_TEXT}
          aria-label="Buscar por nome"
          placeholder="Parte do nome"
          className="min-h-12 min-w-0 flex-1 rounded-control border-2 border-control bg-canvas px-3.5 text-ink placeholder:text-muted"
        />
        <button
          type="submit"
          className="min-h-12 cursor-pointer rounded-control border-2 border-control px-5 font-bold"
        >
          Buscar
        </button>
        {address.drafts && (
          <input
            type="hidden"
            name={DRAFTS_PARAM.name}
            value={DRAFTS_PARAM.value}
          />
        )}
      </Form>
      {filters}
      {list.items.length === 0 ? (
        <Panel>
          <h2 className="text-2xl">Nada encontrado</h2>
          <ButtonLink variant="secondary" href={path}>
            Ver tudo
          </ButtonLink>
        </Panel>
      ) : (
        <ul className="divide-y divide-line">
          {list.items.map((item) => (
            <li key={item.id}>
              <Link
                href={`${path}/${item.id}`}
                className="flex min-h-14 flex-wrap items-center justify-between gap-x-4 py-2"
              >
                <span className="font-bold break-words underline underline-offset-4">
                  {item.name}
                </span>
                <span className="text-muted">{describe(item)}</span>
              </Link>
            </li>
          ))}
        </ul>
      )}
      <Pagination
        page={address.page}
        pageSize={list.pageSize}
        total={list.total}
        hrefFor={(page) => listHref(path, { ...address, page })}
      />
    </>
  );
}
