import Link from "next/link";
import type { ReactNode } from "react";
import { BrandMark } from "./brand-mark";

/** Brand at the top. Alone, it also works in the error page, which runs in the browser. */
export function SiteBar({ children }: { children?: ReactNode }) {
  return (
    <header className="on-color bg-brand">
      <div className="mx-auto flex max-w-3xl items-center justify-between gap-3 px-4 py-2">
        <Link
          href="/"
          className="inline-flex min-h-12 items-center gap-2 font-display text-2xl"
        >
          <BrandMark className="size-10" />
          Cozinema
        </Link>
        {children}
      </div>
    </header>
  );
}
