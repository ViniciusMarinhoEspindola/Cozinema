"use client";

import { SiteHeader } from "@/components/brand/site-header";
import { Button } from "@/components/ui/button";
import { Panel } from "@/components/ui/panel";

/** Unexpected errors. The API being down is expected and has its own message. */
export default function ErrorPage({
  retry,
}: {
  error: unknown;
  retry: () => void;
}) {
  return (
    <>
      <SiteHeader />
      <main className="mx-auto max-w-3xl px-4 py-8">
        <Panel>
          <h1 className="text-3xl">Algo deu errado</h1>
          <p>Tente de novo. Se continuar, volte mais tarde.</p>
          <Button onClick={retry}>Tentar de novo</Button>
        </Panel>
      </main>
    </>
  );
}
