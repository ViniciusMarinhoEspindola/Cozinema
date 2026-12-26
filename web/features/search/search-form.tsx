import Form from "next/form";
import type { FilterKey } from "./search-address";

/** On a colored background. A new text goes back to the first page and keeps the filter. */
export function SearchForm({
  q = "",
  filter = "",
}: {
  q?: string;
  filter?: FilterKey;
}) {
  return (
    <Form action="/busca" role="search" className="flex gap-2">
      <input
        // The field is not controlled: another search in the address needs a new one.
        key={q}
        type="search"
        name="q"
        defaultValue={q}
        maxLength={100}
        aria-label="Buscar"
        placeholder="Obra, prato ou ingrediente"
        className="min-h-12 min-w-0 flex-1 rounded-control border-2 border-plum bg-white px-3.5 text-plum placeholder:text-plum/70"
      />
      {filter && <input type="hidden" name="filtro" value={filter} />}
      <button
        type="submit"
        className="min-h-12 rounded-control bg-plum px-5 font-bold text-white"
      >
        Buscar
      </button>
    </Form>
  );
}
