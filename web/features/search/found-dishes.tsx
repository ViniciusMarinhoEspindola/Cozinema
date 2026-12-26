import { DishCard, DishGrid } from "@/features/dish";
import { describeAppearance } from "@/features/title";
import type { components } from "@/lib/api/schema";

type FoundDish = components["schemas"]["FoundDish"];

export function FoundDishes({ dishes }: { dishes: FoundDish[] }) {
  return (
    <DishGrid>
      {dishes.map((dish) => (
        <li key={dish.slug}>
          <DishCard dish={dish}>
            <FoundIn dish={dish} />
          </DishCard>
        </li>
      ))}
    </DishGrid>
  );
}

export function FoundIn({ dish }: { dish: FoundDish }) {
  return (
    <>
      <span>{dish.appearance.title.name}</span>
      <span>{describeAppearance(dish.appearance)}</span>
    </>
  );
}
