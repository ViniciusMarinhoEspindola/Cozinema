import type { Metadata } from "next";
import { SiteHeader } from "@/components/brand/site-header";
import { ButtonLink } from "@/components/ui/button";
import { Panel } from "@/components/ui/panel";

export const metadata: Metadata = { title: "Não encontrado | Cozinema" };

export default function NotFound() {
  return (
    <>
      <SiteHeader />
      <main className="mx-auto max-w-3xl px-4 py-8">
        <Panel>
          <h1 className="text-3xl">Não encontrado</h1>
          <p>Esta página não existe ou não está mais no ar.</p>
          <ButtonLink href="/">Ir para o início</ButtonLink>
        </Panel>
      </main>
    </>
  );
}
