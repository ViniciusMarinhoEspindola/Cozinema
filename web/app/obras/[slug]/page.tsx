import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { Suspense } from "react";
import { SiteHeader } from "@/components/brand/site-header";
import { ButtonLink } from "@/components/ui/button";
import { LoadingGrid } from "@/components/ui/loading";
import { Pagination } from "@/components/ui/pagination";
import { Panel } from "@/components/ui/panel";
import { Unavailable } from "@/components/ui/unavailable";
import { DishCard, DishGrid, shareImage } from "@/features/dish";
import { describeTitle } from "@/features/title";
import { getTitle } from "@/lib/api/client";
import { parsePage } from "@/lib/page-param";
import { pageMetadata } from "@/lib/site";

export async function generateMetadata({
  params,
  searchParams,
}: PageProps<"/obras/[slug]">): Promise<Metadata> {
  const { slug } = await params;
  const page = parsePage((await searchParams).pagina);
  const result = await getTitle(slug, page);
  if (result.status !== "ok") return {};

  const { name, dishes } = result.data;
  return pageMetadata({
    title: `Comidas de ${name}`,
    description: `Receitas dos pratos que aparecem em ${name}, para fazer em casa.`,
    path: titleHref(slug, page),
    image: shareImage(dishes.items[0]?.illustration ?? ""),
  });
}

function titleHref(slug: string, page: number) {
  return page > 1 ? `/obras/${slug}?pagina=${page}` : `/obras/${slug}`;
}

export default function TitlePage(props: PageProps<"/obras/[slug]">) {
  return (
    <>
      <SiteHeader />
      <main className="mx-auto max-w-3xl px-4 py-8">
        <Suspense fallback={<LoadingGrid />}>
          <TitleContent {...props} />
        </Suspense>
      </main>
    </>
  );
}

async function TitleContent({
  params,
  searchParams,
}: PageProps<"/obras/[slug]">) {
  const { slug } = await params;
  const page = parsePage((await searchParams).pagina);
  const result = await getTitle(slug, page);
  if (result.status === "not-found") notFound();
  if (result.status !== "ok") return <Unavailable />;

  const title = result.data;
  const { items, total, pageSize } = title.dishes;
  const hrefFor = (target: number) => titleHref(title.slug, target);

  return (
    <>
      <h1 className="text-4xl">{title.name}</h1>
      <p className="mt-2 mb-6 text-muted">
        {describeTitle(title)}
        {title.originalName && ` · ${title.originalName}`}
      </p>
      {items.length > 0 ? (
        <>
          <h2 className="mb-3 text-2xl">Pratos</h2>
          <DishGrid>
            {items.map((dish) => (
              <li key={dish.slug}>
                <DishCard dish={dish} />
              </li>
            ))}
          </DishGrid>
          <Pagination
            page={page}
            pageSize={pageSize}
            total={total}
            hrefFor={hrefFor}
          />
        </>
      ) : (
        <Panel>
          <h2 className="text-2xl">Esta página não tem mais pratos</h2>
          <ButtonLink href={hrefFor(1)}>Ir para a primeira página</ButtonLink>
        </Panel>
      )}
    </>
  );
}
