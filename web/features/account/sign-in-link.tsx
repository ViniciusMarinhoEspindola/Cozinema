"use client";

import Link from "next/link";
import { usePathname, useSearchParams } from "next/navigation";
import { signInHref } from "./addresses";
import { HEADER_LINK } from "./header-link";

export function SignInLink() {
  const pathname = usePathname();
  const query = useSearchParams().toString();
  return (
    <Link
      href={signInHref(query ? `${pathname}?${query}` : pathname)}
      className={HEADER_LINK}
    >
      Entrar
    </Link>
  );
}
