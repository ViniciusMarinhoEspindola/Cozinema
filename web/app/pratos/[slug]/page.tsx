import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { Suspense } from "react";
import { SiteHeader } from "@/components/brand/site-header";
import { Loading } from "@/components/ui/loading";
import { Skeleton } from "@/components/ui/skeleton";
import { Unavailable } from "@/components/ui/unavailable";
import {
  DishIllustration,
  getIllustration,
  RecipeList,
  Scenes,
  shareImage,
} from "@/features/dish";
import { describeAppearance } from "@/features/title";
import { getDish } from "@/lib/api/client";
import { pageMetadata } from "@/lib/site";

export async function generateMetadata({
  params,
}: PageProps<"/pratos/[slug]">): Promise<Metadata> {
  const { slug } = await params;
  const result = await getDish(slug);
  if (result.status !== "ok") return {};

  // The description of the scene stays out: it may have a spoiler.
  const { name, illustration, appearances } = result.data;
  const titles = [...new Set(appearances.map(({ title }) => title.name))];
  const where = appearances
    .map((item) => `${item.title.name} (${describeAppearance(item)})`)
    .join(", ");
  return pageMetadata({
    title: `${name}, de ${titles.join(" e ")}`,
    description: `Como fazer ${name}, o prato que aparece em ${where}.`,
    path: `/pratos/${slug}`,
    image: shareImage(illustration),
  });
}

export default function DishPage({ params }: PageProps<"/pratos/[slug]">) {
  return (
    <>
      <SiteHeader />
      <main>
        <Suspense fallback={<LoadingDish />}>
          <DishContent params={params} />
        </Suspense>
      </main>
    </>
  );
}

async function DishContent({
  params,
}: Pick<PageProps<"/pratos/[slug]">, "params">) {
  const { slug } = await params;
  const result = await getDish(slug);
  if (result.status === "not-found") notFound();
  if (result.status !== "ok") {
    return (
      <div className="mx-auto max-w-3xl px-4 py-8">
        <Unavailable />
      </div>
    );
  }

  const dish = result.data;
  return (
    <>
      <div
        className={`on-color ${getIllustration(dish.illustration).background}`}
      >
        <div className="mx-auto max-w-3xl px-4 pt-4 pb-6">
          <DishIllustration
            illustration={dish.illustration}
            className="max-h-80 w-full"
          />
          <h1 className="mt-1 mb-2 text-4xl sm:text-5xl">{dish.name}</h1>
          <Scenes appearances={dish.appearances} />
        </div>
      </div>
      <div className="mx-auto max-w-3xl px-4 py-8">
        <h2 className="mb-3 text-2xl">Escolha a receita</h2>
        <RecipeList recipes={dish.recipes} />
      </div>
    </>
  );
}

function LoadingDish() {
  return (
    <Loading>
      <div className="mx-auto flex max-w-3xl flex-col gap-4 px-4 py-4">
        <Skeleton className="h-64" />
        <Skeleton className="h-12 w-2/3" />
        <Skeleton className="h-24" />
        <Skeleton className="h-24" />
      </div>
    </Loading>
  );
}
