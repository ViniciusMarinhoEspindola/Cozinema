import type { Metadata } from "next";
import { Suspense } from "react";
import { SiteHeader } from "@/components/brand/site-header";
import { ButtonAnchor } from "@/components/ui/button";
import { Loading } from "@/components/ui/loading";
import { Notice } from "@/components/ui/notice";
import { Skeleton } from "@/components/ui/skeleton";
import { googleHref } from "@/features/account";

export const metadata: Metadata = {
  title: "Entrar",
  robots: { index: false },
};

const errors = new Map([
  ["falhou", "Não foi possível entrar. Tente de novo."],
  [
    "indisponivel",
    "O login não está disponível agora. O resto do site funciona normalmente.",
  ],
]);

export default function SignInPage({ searchParams }: PageProps<"/entrar">) {
  return (
    <>
      <SiteHeader />
      <main className="mx-auto flex max-w-3xl flex-col items-start gap-4 px-4 py-8">
        <h1 className="text-4xl">Entrar</h1>
        <p>Para buscar e cozinhar, você não precisa entrar.</p>
        <p>
          O login usa a sua conta Google. O Cozinema guarda só o seu nome, o seu
          e-mail e o identificador da conta, e nunca vê a sua senha. Você pode
          excluir tudo quando quiser.
        </p>
        <Suspense
          fallback={
            <Loading>
              <Skeleton className="h-12 w-56" />
            </Loading>
          }
        >
          <GoogleButton searchParams={searchParams} />
        </Suspense>
      </main>
    </>
  );
}

async function GoogleButton({
  searchParams,
}: Pick<PageProps<"/entrar">, "searchParams">) {
  const { de, erro } = await searchParams;
  const error = typeof erro === "string" ? errors.get(erro) : undefined;
  return (
    <>
      {error && <Notice>{error}</Notice>}
      <ButtonAnchor href={googleHref(typeof de === "string" ? de : undefined)}>
        Continuar com o Google
      </ButtonAnchor>
    </>
  );
}
