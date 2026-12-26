import type { Metadata } from "next";
import Link from "next/link";
import { notFound } from "next/navigation";
import { Suspense } from "react";
import { SiteHeader } from "@/components/brand/site-header";
import { Loading } from "@/components/ui/loading";
import { Skeleton } from "@/components/ui/skeleton";
import { Unavailable } from "@/components/ui/unavailable";
import { CookLink, signSteps } from "@/features/cook";
import { DishIllustration, getIllustration, shareImage } from "@/features/dish";
import {
  AlcoholWarning,
  Allergens,
  difficultyLabels,
  formatTimer,
  Ingredients,
  RecipeStructuredData,
  SceneTimes,
} from "@/features/recipe";
import { getDish, getRecipe } from "@/lib/api/client";
import { absoluteUrl, pageMetadata } from "@/lib/site";

export async function generateMetadata({
  params,
}: PageProps<"/receitas/[id]">): Promise<Metadata> {
  const { id } = await params;
  const result = await getRecipe(id);
  if (result.status !== "ok") return {};

  const { name, description, dish, minutes } = result.data;
  const summary = `Receita de ${dish.name} em ${minutes} minutos.`;
  return pageMetadata({
    title: `${dish.name}: ${name}`,
    description: description ? `${summary} ${description}` : summary,
    path: `/receitas/${result.data.id}`,
    image: shareImage(dish.illustration),
  });
}

export default function RecipePage({ params }: PageProps<"/receitas/[id]">) {
  return (
    <>
      <SiteHeader />
      <main>
        <Suspense fallback={<LoadingRecipe />}>
          <RecipeContent params={params} />
        </Suspense>
      </main>
    </>
  );
}

async function RecipeContent({
  params,
}: Pick<PageProps<"/receitas/[id]">, "params">) {
  const { id } = await params;
  const result = await getRecipe(id);
  if (result.status === "not-found") notFound();
  if (result.status !== "ok") {
    return (
      <div className="mx-auto max-w-3xl px-4 py-8">
        <Unavailable />
      </div>
    );
  }

  const recipe = result.data;
  return (
    <>
      <RecipeStructuredData
        recipe={recipe}
        url={absoluteUrl(`/receitas/${recipe.id}`)}
        image={absoluteUrl(shareImage(recipe.dish.illustration))}
      />
      <div
        className={`on-color ${getIllustration(recipe.dish.illustration).background}`}
      >
        <div className="mx-auto flex max-w-3xl items-center gap-4 px-4 py-5">
          <DishIllustration
            illustration={recipe.dish.illustration}
            className="w-28 shrink-0 sm:w-44"
          />
          <div className="min-w-0">
            <Link
              href={`/pratos/${recipe.dish.slug}`}
              className="inline-flex min-h-11 items-center font-bold underline underline-offset-4"
            >
              {recipe.dish.name}
            </Link>
            <h1 className="text-3xl sm:text-4xl">{recipe.name}</h1>
            {recipe.description && <p className="mt-2">{recipe.description}</p>}
          </div>
        </div>
      </div>
      <div className="mx-auto flex max-w-3xl flex-col gap-6 px-4 py-6">
        <dl className="flex flex-wrap gap-x-8 gap-y-2">
          <Fact name="Preparo" value={`${recipe.minutes} min`} />
          <Fact
            name="Dificuldade"
            value={difficultyLabels[recipe.difficulty]}
          />
          <Fact name="Passos" value={String(recipe.steps.length)} />
        </dl>
        {recipe.containsAlcohol && <AlcoholWarning />}
        {/* No loading state: most dishes have no time to show. */}
        <Suspense fallback={null}>
          <Scenes dish={recipe.dish.slug} recipeMinutes={recipe.minutes} />
        </Suspense>
        <Ingredients
          ingredients={recipe.ingredients}
          originalServings={recipe.servings}
        />
        <Allergens recipe={recipe} />
        <section>
          <h2 className="mb-2 text-2xl">Preparo</h2>
          <ol className="list-decimal pl-6 marker:font-bold">
            {recipe.steps.map((step, index) => (
              <li key={index} className="py-2 pl-1">
                {step.text}
                {step.timerSeconds !== null && (
                  <span className="block text-sm text-muted">
                    Timer: {formatTimer(step.timerSeconds)}
                  </span>
                )}
              </li>
            ))}
          </ol>
        </section>
        <div className="sticky bottom-0 bg-canvas pt-3 pb-[calc(0.75rem+env(safe-area-inset-bottom))]">
          <CookLink recipeId={recipe.id} signature={signSteps(recipe.steps)} />
        </div>
      </div>
    </>
  );
}

/** The scenes belong to the dish. If they fail, the recipe is still useful without them. */
async function Scenes({
  dish,
  recipeMinutes,
}: {
  dish: string;
  recipeMinutes: number;
}) {
  const result = await getDish(dish);
  if (result.status !== "ok") return null;
  return (
    <SceneTimes
      appearances={result.data.appearances}
      recipeMinutes={recipeMinutes}
    />
  );
}

function Fact({ name, value }: { name: string; value: string }) {
  return (
    <div className="flex flex-col-reverse">
      <dt className="text-sm text-muted">{name}</dt>
      <dd className="text-lg font-bold">{value}</dd>
    </div>
  );
}

function LoadingRecipe() {
  return (
    <Loading>
      <div className="mx-auto flex max-w-3xl flex-col gap-4 px-4 py-4">
        <Skeleton className="h-32" />
        <Skeleton className="h-12 w-2/3" />
        <Skeleton className="h-72" />
      </div>
    </Loading>
  );
}
