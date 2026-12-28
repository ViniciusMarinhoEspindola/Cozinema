import type { Metadata } from "next";
import { connection } from "next/server";
import { Suspense } from "react";
import { BrandMark } from "@/components/brand/brand-mark";
import { ButtonLink } from "@/components/ui/button";
import { LoadingGrid } from "@/components/ui/loading";
import { Panel } from "@/components/ui/panel";
import { Unavailable } from "@/components/ui/unavailable";
import { AccountLink } from "@/features/account";
import { DishHighlight, pickDishOfTheDay, shareImage } from "@/features/dish";
import {
  FilterLinks,
  FoundDishes,
  FoundIn,
  SearchForm,
  searchHref,
} from "@/features/search";
import { searchDishes } from "@/lib/api/client";
import { pageMetadata } from "@/lib/site";

export async function generateMetadata(): Promise<Metadata> {
  // The address of the site is only known when it runs.
  await connection();
  return pageMetadata({
    title: { absolute: "Cozinema: receitas de filmes, séries e animes" },
    description: "Receitas de comidas que aparecem em filmes, séries e animes.",
    path: "/",
    image: shareImage(""),
  });
}

export default function HomePage() {
  return (
    <>
      <header className="on-color bg-brand">
        <div className="mx-auto max-w-3xl px-4 py-6">
          <div className="mb-4 flex items-center gap-3">
            <BrandMark className="w-16 shrink-0 sm:w-20" />
            <div>
              <h1 className="text-4xl sm:text-5xl">Cozinema</h1>
              <p className="mt-1 text-lg font-semibold">O prato em cena</p>
            </div>
            <div className="ml-auto self-start">
              <AccountLink />
            </div>
          </div>
          <SearchForm />
        </div>
      </header>
      <main className="mx-auto max-w-3xl px-4 pb-8">
        <FilterLinks selected="" />
        <Suspense fallback={<LoadingGrid />}>
          <Catalog />
        </Suspense>
      </main>
    </>
  );
}

async function Catalog() {
  // The dish of the day depends on when the page is opened, not on when the site was built.
  await connection();
  const result = await searchDishes({});
  if (result.status !== "ok") return <Unavailable />;

  const { items, total } = result.data;
  const dishOfTheDay = pickDishOfTheDay(items, new Date());
  if (!dishOfTheDay) {
    return (
      <Panel>
        <h2 className="text-2xl">Ainda não há pratos</h2>
        <p>Volte em breve.</p>
      </Panel>
    );
  }

  return (
    <div className="flex flex-col gap-4">
      <DishHighlight dish={dishOfTheDay} label="Prato do dia">
        <FoundIn dish={dishOfTheDay} />
      </DishHighlight>
      <h2 className="sr-only">Pratos</h2>
      <FoundDishes dishes={items.filter((dish) => dish !== dishOfTheDay)} />
      {total > items.length && (
        <ButtonLink
          variant="secondary"
          className="self-start"
          href={searchHref({ page: 2 })}
        >
          Ver mais pratos
        </ButtonLink>
      )}
    </div>
  );
}
