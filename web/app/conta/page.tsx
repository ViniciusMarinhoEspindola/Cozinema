import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { Suspense } from "react";
import { SiteHeader } from "@/components/brand/site-header";
import { ButtonLink } from "@/components/ui/button";
import { Loading } from "@/components/ui/loading";
import { Skeleton } from "@/components/ui/skeleton";
import { Unavailable } from "@/components/ui/unavailable";
import { AccountActions, signInHref } from "@/features/account";
import { getAccount } from "@/lib/api/client";

export const metadata: Metadata = {
  title: "Sua conta",
  robots: { index: false },
};

export default function AccountPage() {
  return (
    <>
      <SiteHeader />
      <main className="mx-auto max-w-3xl px-4 py-8">
        <h1 className="mb-6 text-4xl">Sua conta</h1>
        <Suspense
          fallback={
            <Loading>
              <Skeleton className="h-40" />
            </Loading>
          }
        >
          <Account />
        </Suspense>
      </main>
    </>
  );
}

async function Account() {
  const result = await getAccount();
  if (result.status === "signed-out") redirect(signInHref("/conta"));
  if (result.status !== "ok") return <Unavailable />;

  const { displayName, email, role } = result.data;
  return (
    <>
      <dl className="mb-6 grid grid-cols-[auto_1fr] gap-x-4 gap-y-2">
        <dt className="text-muted">Nome</dt>
        <dd className="font-bold break-words">{displayName}</dd>
        <dt className="text-muted">E-mail</dt>
        <dd className="font-bold break-all">{email}</dd>
        {role === "Administrator" && (
          <>
            <dt className="text-muted">Acesso</dt>
            <dd className="font-bold">Administração</dd>
          </>
        )}
      </dl>
      {role === "Administrator" && (
        <ButtonLink href="/admin" className="mb-6">
          Administrar o catálogo
        </ButtonLink>
      )}
      <p className="mb-6 text-muted">
        O nome e o e-mail vêm da sua conta Google e só aparecem para você.
      </p>
      <noscript>
        <p className="mb-6">
          Para sair ou excluir a conta, ative o JavaScript.
        </p>
      </noscript>
      <AccountActions />
    </>
  );
}
