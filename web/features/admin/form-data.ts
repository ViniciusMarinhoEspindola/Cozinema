/** What a form has, in the shape that the API expects. */

export function textOf(data: FormData, name: string): string {
  return String(data.get(name) ?? "").trim();
}

/** Null is how the API says "not informed". */
export function optionalText(data: FormData, name: string): string | null {
  return textOf(data, name) || null;
}

export function optionalNumber(data: FormData, name: string): number | null {
  const text = textOf(data, name);
  return text === "" ? null : Number(text);
}

/** Suggestion of address for a name: "Ação à mesa!" becomes "acao-a-mesa". */
export function slugFor(name: string): string {
  return name
    .normalize("NFD")
    .replace(/\p{Diacritic}/gu, "")
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .slice(0, 100)
    .replace(/^-|-$/g, "");
}
