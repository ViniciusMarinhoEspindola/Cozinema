"use client";

import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";

// What each form with changes does to lose them. A page can have many, and Next.js hides the other pages, which
// takes their forms out.
const forms = new Map<() => void, { saving: boolean }>();

/** While there is something to lose, asks before leaving through a link or closing the page. */
export function UnsavedGuard({
  onDiscard,
  saving,
}: {
  onDiscard: () => void;
  /** What was already sent cannot be taken back. */
  saving: boolean;
}) {
  const router = useRouter();
  const [target, setTarget] = useState<{
    href: string;
    saving: boolean;
  } | null>(null);

  useEffect(() => {
    forms.set(onDiscard, { saving });
    return () => void forms.delete(onDiscard);
  }, [onDiscard, saving]);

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
      setTarget({
        href: link.href,
        saving: [...forms.values()].some((form) => form.saving),
      });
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
        for (const discard of [...forms.keys()]) discard();
        const url = new URL(target!.href);
        router.push(`${url.pathname}${url.search}`);
      }}
    >
      <p>
        {target?.saving
          ? "O que está sendo salvo agora ainda pode ser gravado. O resto do que você mudou nesta página será perdido."
          : "O que você mudou nesta página será perdido."}
      </p>
    </ConfirmDialog>
  );
}
