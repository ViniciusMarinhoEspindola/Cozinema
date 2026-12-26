import { ChipLink } from "@/components/ui/chip-link";
import { type FilterKey, filters, searchHref } from "./search-address";

/** Changing the filter keeps the text and goes back to the first page. */
export function FilterLinks({
  q = "",
  selected,
}: {
  q?: string;
  selected?: FilterKey;
}) {
  return (
    <nav aria-label="Filtros" className="-mx-4 flex gap-2 overflow-x-auto p-4">
      {filters.map(({ key, label }) => (
        <ChipLink
          key={key}
          href={searchHref({ q, filter: key })}
          selected={key === selected}
        >
          {label}
        </ChipLink>
      ))}
    </nav>
  );
}
