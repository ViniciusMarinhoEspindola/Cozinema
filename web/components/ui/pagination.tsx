import { ButtonLink } from "./button";

export function Pagination({
  page,
  pageSize,
  total,
  hrefFor,
}: {
  page: number;
  pageSize: number;
  total: number;
  hrefFor: (page: number) => string;
}) {
  const lastPage = Math.ceil(total / pageSize);
  if (lastPage <= 1) return null;

  return (
    <nav
      aria-label="Páginas"
      className="mt-6 flex flex-wrap items-center gap-3"
    >
      {page > 1 && (
        <ButtonLink variant="secondary" href={hrefFor(page - 1)}>
          Anterior
        </ButtonLink>
      )}
      <span>
        Página {page} de {lastPage}
      </span>
      {page < lastPage && (
        <ButtonLink variant="secondary" href={hrefFor(page + 1)}>
          Próxima
        </ButtonLink>
      )}
    </nav>
  );
}
