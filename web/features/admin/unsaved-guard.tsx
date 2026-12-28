"use client";

import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";

/** While there is something to lose, asks before leaving through a link or closing the page. */
export function UnsavedGuard({ onDiscard }: { onDiscard: () => void }) {
  const router = useRouter();
  const [target, setTarget] = useState<string | null>(null);

  useEffect(() => {
    // On the document and before the links see the click, so it covers the ones of the header too.
    function onClick(event: MouseEvent) {
      const link =
        event.target instanceof Element ? event.target.closest("a") : null;
      const elsewhere =
        event.ctrlKey || event.metaKey || event.shiftKey || event.altKey;
      if (!link?.href || link.target || link.download || elsewhere) return;
      // Leaves the page, so the browser itself asks.
      if (link.origin !== window.location.origin) return;
      event.preventDefault();
      event.stopImmediatePropagation();
      setTarget(link.href);
    }
    function onBeforeUnload(event: BeforeUnloadEvent) {
      event.preventDefault();
    }
    document.addEventListener("click", onClick, { capture: true });
    window.addEventListener("beforeunload", onBeforeUnload);
    return () => {
      document.removeEventListener("click", onClick, { capture: true });
      window.removeEventListener("beforeunload", onBeforeUnload);
    };
  }, []);

  return (
    <ConfirmDialog
      open={target !== null}
      title="Sair sem salvar?"
      confirmLabel="Sair sem salvar"
      cancelLabel="Continuar editando"
      onCancel={() => setTarget(null)}
      onConfirm={() => {
        onDiscard();
        const url = new URL(target!);
        router.push(`${url.pathname}${url.search}`);
      }}
    >
      <p>O que você mudou nesta página será perdido.</p>
    </ConfirmDialog>
  );
}
