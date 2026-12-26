import { Skeleton } from "./skeleton";

/** Grid of dishes that are loading. */
export function LoadingGrid() {
  return (
    <Loading>
      <div className="grid grid-cols-[repeat(auto-fill,minmax(9.5rem,1fr))] gap-3">
        {Array.from({ length: 6 }, (_, index) => (
          <Skeleton key={index} className="aspect-[4/5]" />
        ))}
      </div>
    </Loading>
  );
}

/** "data-loading" lets the layout hide it when there is no JavaScript to replace it. */
export function Loading({ children }: { children: React.ReactNode }) {
  return (
    <div data-loading="">
      <p className="sr-only">Carregando…</p>
      {children}
    </div>
  );
}
