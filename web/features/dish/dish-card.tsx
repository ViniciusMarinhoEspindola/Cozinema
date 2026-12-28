import Link from "next/link";
import type { ReactNode } from "react";
import type { components } from "@/lib/api/schema";
import { DishIllustration } from "./dish-illustration";
import { getIllustration } from "./illustrations";

type DishSummary = components["schemas"]["DishSummary"];

export function DishCard({
  dish,
  children,
}: {
  dish: DishSummary;
  children?: ReactNode;
}) {
  return (
    <Link
      href={`/pratos/${dish.slug}`}
      className={`on-color flex h-full flex-col overflow-hidden rounded-card ${getIllustration(dish.illustration).background}`}
    >
      <DishIllustration illustration={dish.illustration} className="w-full" />
      <span className="flex flex-col gap-1 px-3.5 pt-0.5 pb-4 text-sm">
        <span className="font-display text-lg/tight">{dish.name}</span>
        {children}
      </span>
    </Link>
  );
}

/** Larger card, for one dish in evidence. */
export function DishHighlight({
  dish,
  label,
  children,
}: {
  dish: DishSummary;
  label: string;
  children?: ReactNode;
}) {
  return (
    <Link
      href={`/pratos/${dish.slug}`}
      className={`on-color block overflow-hidden rounded-hero ${getIllustration(dish.illustration).background}`}
    >
      <DishIllustration
        illustration={dish.illustration}
        className="max-h-80 w-full"
        loadFirst
      />
      <span className="flex flex-col gap-1 px-5 pt-1 pb-5">
        <span className="font-semibold">{label}</span>
        <span className="font-display text-3xl/tight sm:text-4xl/tight">
          {dish.name}
        </span>
        {children}
      </span>
    </Link>
  );
}

export function DishGrid({ children }: { children: ReactNode }) {
  return (
    <ul className="grid grid-cols-[repeat(auto-fill,minmax(9.5rem,1fr))] gap-3">
      {children}
    </ul>
  );
}
