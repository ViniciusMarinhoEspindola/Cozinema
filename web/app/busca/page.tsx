import type { Metadata } from "next";
import { Suspense } from "react";
import { SiteHeader } from "@/components/brand/site-header";
import { LoadingGrid } from "@/components/ui/loading";
import {
  FilterLinks,
  parseSearchAddress,
  SearchForm,
  SearchResults,
  toApiQuery,
} from "@/features/search";
import { searchDishes } from "@/lib/api/client";

// Results change all the time. Search engines follow the links to the dishes.
export const metadata: Metadata = {
  title: "Buscar pratos",
  robots: { index: false, follow: true },
};

export default function SearchPage({ searchParams }: PageProps<"/busca">) {
  return (
    <>
      <SiteHeader />
      <main>
        <h1 className="sr-only">Buscar pratos</h1>
        <Suspense fallback={<LoadingSearch />}>
          <Search searchParams={searchParams} />
        </Suspense>
      </main>
    </>
  );
}

async function Search({
  searchParams,
}: Pick<PageProps<"/busca">, "searchParams">) {
  const address = parseSearchAddress(await searchParams);
  return (
    <>
      <SearchBar>
        <SearchForm q={address.q} filter={address.filter} />
      </SearchBar>
      <div className="mx-auto max-w-3xl px-4 pb-8">
        <FilterLinks q={address.q} selected={address.filter} />
        {/* The key brings the loading state back when the search changes. */}
        <Suspense key={JSON.stringify(address)} fallback={<LoadingGrid />}>
          <Results address={address} />
        </Suspense>
      </div>
    </>
  );
}

async function Results({
  address,
}: {
  address: ReturnType<typeof parseSearchAddress>;
}) {
  return (
    <SearchResults
      address={address}
      result={await searchDishes(toApiQuery(address))}
    />
  );
}

function LoadingSearch() {
  return (
    <div data-loading="">
      <SearchBar>
        <SearchForm />
      </SearchBar>
      <div className="mx-auto max-w-3xl px-4 pb-8">
        <FilterLinks />
        <LoadingGrid />
      </div>
    </div>
  );
}

function SearchBar({ children }: { children: React.ReactNode }) {
  return (
    <div className="on-color bg-brand">
      <div className="mx-auto max-w-3xl px-4 pt-1 pb-5">{children}</div>
    </div>
  );
}
