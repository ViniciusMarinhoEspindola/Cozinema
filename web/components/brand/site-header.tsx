import Link from "next/link";
import { BrandMark } from "./brand-mark";

/** Top of every page except the home page, which shows the brand in full. */
export function SiteHeader() {
  return (
    <header className="on-color bg-brand">
      <div className="mx-auto max-w-3xl px-4 py-2">
        <Link
          href="/"
          className="inline-flex min-h-12 items-center gap-2 font-display text-2xl"
        >
          <BrandMark className="size-10" />
          Cozinema
        </Link>
      </div>
    </header>
  );
}
