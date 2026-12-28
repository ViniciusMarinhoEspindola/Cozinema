import { cookies } from "next/headers";
import Link from "next/link";
import { Suspense } from "react";
import { SESSION_COOKIE } from "@/lib/session";
import { KeepSession } from "./keep-session";
import { HEADER_LINK } from "./header-link";
import { SignInLink } from "./sign-in-link";

/** Entry to the account in the header. The page does not wait for it. */
export function AccountLink() {
  return (
    <Suspense fallback={<div data-loading="" className="min-h-12" />}>
      <LinkForVisitorOrMember />
    </Suspense>
  );
}

// Only looks for the cookie: asking the API would cost a request in each page, just for a link.
async function LinkForVisitorOrMember() {
  if (!(await cookies()).has(SESSION_COOKIE)) return <SignInLink />;
  return (
    <>
      <KeepSession />
      <Link href="/conta" className={HEADER_LINK}>
        Conta
      </Link>
    </>
  );
}
