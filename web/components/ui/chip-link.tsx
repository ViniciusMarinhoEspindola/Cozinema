import Link from "next/link";
import type { ComponentProps } from "react";

/** One option of a filter kept in the address. */
export function ChipLink({
  selected,
  ...props
}: Omit<ComponentProps<typeof Link>, "className"> & { selected: boolean }) {
  return (
    <Link
      aria-current={selected ? "true" : undefined}
      className={`inline-flex min-h-11 shrink-0 items-center rounded-full px-4 font-bold ${selected ? "bg-ink text-canvas" : "bg-surface text-ink"}`}
      {...props}
    />
  );
}
