import Link from "next/link";
import { notFound, redirect } from "next/navigation";
import { type ReactNode, Suspense } from "react";
import { ButtonLink } from "@/components/ui/button";
import { Loading } from "@/components/ui/loading";
import { Panel } from "@/components/ui/panel";
import { Skeleton } from "@/components/ui/skeleton";
import { Unavailable } from "@/components/ui/unavailable";
import { signInHref } from "@/features/account";
import { type ApiResult, getAccount } from "@/lib/api/client";

/** Loading state of what only an administrator sees. */
export function AdminContent({ children }: { children: ReactNode }) {
  return (
    <Suspense
      fallback={
        <Loading>
          <Skeleton className="mb-6 h-10 w-56" />
          <Skeleton className="h-64" />
        </Loading>
      }
    >
      {children}
    </Suspense>
  );
}

/** For the pages that read nothing else. The API is what protects the data. */
export async function getAdminAccess(): Promise<ApiResult<null>> {
  const account = await getAccount();
  if (account.status !== "ok") return account;
  return account.data.role === "Administrator"
    ? { status: "ok", data: null }
    : { status: "forbidden" };
}

export function SiteLink({ href }: { href: string }) {
  return (
    <Link
      href={href}
      className="mb-5 inline-flex min-h-11 items-center underline underline-offset-4"
    >
      Ver no site
    </Link>
  );
}

/** What to show instead of the page. */
export function AdminProblem({
  status,
  path,
}: {
  status: Exclude<ApiResult<unknown>["status"], "ok">;
  /** Address of the page, to come back after the login. */
  path: string;
}) {
  if (status === "signed-out") redirect(signInHref(path));
  if (status === "not-found") notFound();
  if (status !== "forbidden") return <Unavailable />;
  return (
    <Panel>
      <h1 className="text-3xl">Sem acesso</h1>
      <p>Sua conta não pode administrar o catálogo.</p>
      <ButtonLink href="/">Ir para o início</ButtonLink>
    </Panel>
  );
}
