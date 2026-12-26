import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { Suspense } from "react";
import { SiteHeader } from "@/components/brand/site-header";
import { Loading } from "@/components/ui/loading";
import { Unavailable } from "@/components/ui/unavailable";
import { CookMode } from "@/features/cook";
import { getIllustration } from "@/features/dish";
import { getRecipe } from "@/lib/api/client";

// The recipe itself is the page for search engines.
export const metadata: Metadata = {
  title: "Modo cozinhar",
  robots: { index: false },
};

export default function CookPage({
  params,
}: PageProps<"/receitas/[id]/cozinhar">) {
  return (
    <Suspense fallback={<LoadingCook />}>
      <CookContent params={params} />
    </Suspense>
  );
}

async function CookContent({
  params,
}: Pick<PageProps<"/receitas/[id]/cozinhar">, "params">) {
  const { id } = await params;
  const result = await getRecipe(id);
  if (result.status === "not-found") notFound();
  if (result.status !== "ok") {
    return (
      <>
        <SiteHeader />
        <main className="mx-auto max-w-3xl px-4 py-8">
          <Unavailable />
        </main>
      </>
    );
  }

  const { name, dish, servings, steps } = result.data;
  return (
    <main
      className={`on-color min-h-dvh ${getIllustration(dish.illustration).background}`}
    >
      <noscript>
        <p className="px-4 py-8 text-xl">
          O modo cozinhar precisa de JavaScript. O preparo completo está na
          página da receita.
        </p>
      </noscript>
      <CookMode
        recipe={{
          id: result.data.id,
          name,
          dishName: dish.name,
          servings,
          steps,
        }}
      />
    </main>
  );
}

function LoadingCook() {
  return (
    <Loading>
      <div className="min-h-dvh bg-surface" />
    </Loading>
  );
}
