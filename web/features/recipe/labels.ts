import type { components } from "@/lib/api/schema";

type Schemas = components["schemas"];

export const difficultyLabels: Record<Schemas["Difficulty"], string> = {
  Easy: "Fácil",
  Medium: "Médio",
  Hard: "Difícil",
};

export const allergenLabels: Record<Schemas["Allergen"], string> = {
  Cereals: "trigo, centeio, cevada ou aveia",
  Crustaceans: "crustáceos",
  Eggs: "ovos",
  Fish: "peixes",
  Peanuts: "amendoim",
  Soy: "soja",
  Milk: "leite",
  Almonds: "amêndoa",
  Hazelnuts: "avelã",
  CashewNuts: "castanha-de-caju",
  BrazilNuts: "castanha-do-brasil",
  Macadamias: "macadâmia",
  Walnuts: "noz",
  Pecans: "pecã",
  Pistachios: "pistache",
  PineNuts: "pinoli",
  Chestnuts: "castanha",
};

/** "8 min", "30 s" or "1 min 30 s". */
export function formatTimer(seconds: number): string {
  const minutes = Math.floor(seconds / 60);
  const rest = seconds % 60;
  return [minutes > 0 && `${minutes} min`, rest > 0 && `${rest} s`]
    .filter(Boolean)
    .join(" ");
}
