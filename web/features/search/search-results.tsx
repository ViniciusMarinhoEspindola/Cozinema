import { ButtonLink } from "@/components/ui/button";
import { Pagination } from "@/components/ui/pagination";
import { Panel } from "@/components/ui/panel";
import { Unavailable } from "@/components/ui/unavailable";
import type { ApiResult } from "@/lib/api/client";
import type { components } from "@/lib/api/schema";
import { FoundDishes } from "./found-dishes";
import { type SearchAddress, searchHref } from "./search-address";

export function SearchResults({
  address,
  result,
}: {
  address: SearchAddress;
  result: ApiResult<components["schemas"]["SearchResults"]>;
}) {
  if (result.status === "invalid") {
    return (
      <Panel>
        <h2 className="text-2xl">Busca longa demais</h2>
        <p>Use até 100 letras e 8 palavras.</p>
      </Panel>
    );
  }
  if (result.status !== "ok") return <Unavailable />;

  const { items, total, pageSize, approximate } = result.data;
  if (items.length === 0) {
    const pastTheEnd = total > 0;
    return (
      <Panel>
        <h2 className="text-2xl">Nenhum prato encontrado</h2>
        <p>
          {pastTheEnd
            ? "Esta página não tem mais pratos."
            : "Tente outra palavra ou outro filtro."}
        </p>
        <ButtonLink
          href={pastTheEnd ? searchHref({ ...address, page: 1 }) : "/busca"}
        >
          {pastTheEnd ? "Ir para a primeira página" : "Ver todos os pratos"}
        </ButtonLink>
      </Panel>
    );
  }

  return (
    <>
      <p className="mb-4 text-muted">
        {approximate
          ? "Não achamos exatamente isso. Veja resultados parecidos."
          : `${total} ${total === 1 ? "prato" : "pratos"}`}
      </p>
      <FoundDishes dishes={items} />
      <Pagination
        page={address.page}
        pageSize={pageSize}
        total={total}
        hrefFor={(page) => searchHref({ ...address, page })}
      />
    </>
  );
}
