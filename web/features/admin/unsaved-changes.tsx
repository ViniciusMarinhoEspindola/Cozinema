"use client";

import { useRouter } from "next/navigation";
import {
  createContext,
  type ReactNode,
  startTransition,
  useContext,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
} from "react";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";

type Form = {
  /** What was already sent cannot be taken back. */
  saving: boolean;
  discard: () => void;
};

const UnsavedContext = createContext<{
  register: (id: string, form: Form | null) => void;
  isLeaving: () => boolean;
}>({ register: () => {}, isLeaving: () => false });

/**
 * For a form: null when it has nothing to lose. Answers with a function that says if the person is already
 * leaving through a link, so a save that ends then does not take them somewhere else.
 */
export function useUnsaved(form: Form | null) {
  const id = useId();
  const { register, isLeaving } = useContext(UnsavedContext);
  useEffect(() => {
    register(id, form);
    // Next.js hides the last pages, which also ends their effects.
    return () => register(id, null);
  });
  return isLeaving;
}

/**
 * While a form of the page has something to lose, asks before leaving through a link or closing the page. It is
 * around the pages, so the question does not depend on a form that may be saved meanwhile.
 */
export function UnsavedChanges({ children }: { children: ReactNode }) {
  const router = useRouter();
  const [forms, setForms] = useState<ReadonlyMap<string, Form>>(new Map());
  const [target, setTarget] = useState<string | null>(null);
  const leaving = useRef(false);
  const unsaved = forms.size > 0;

  const context = useMemo(
    () => ({
      register(id: string, form: Form | null) {
        setForms((current) => {
          if (!form && !current.has(id)) return current;
          const next = new Map(current);
          if (form) next.set(id, form);
          else next.delete(id);
          return next;
        });
      },
      isLeaving: () => leaving.current,
    }),
    [],
  );

  function ask(href: string | null) {
    leaving.current = href !== null;
    setTarget(href);
  }

  useEffect(() => {
    if (!unsaved) return;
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
      ask(link.href);
    }
    function onBeforeUnload(event: BeforeUnloadEvent) {
      event.preventDefault();
    }
    // The person went somewhere else with the buttons of the browser.
    function onPopState() {
      ask(null);
    }
    document.addEventListener("click", onClick, { capture: true });
    window.addEventListener("beforeunload", onBeforeUnload);
    window.addEventListener("popstate", onPopState);
    return () => {
      document.removeEventListener("click", onClick, { capture: true });
      window.removeEventListener("beforeunload", onBeforeUnload);
      window.removeEventListener("popstate", onPopState);
    };
  }, [unsaved]);

  // Nothing left to lose, because it was discarded or because the save ended while the question was open.
  useEffect(() => {
    if (target === null || unsaved) return;
    const url = new URL(target);
    startTransition(() => {
      ask(null);
      router.push(`${url.pathname}${url.search}`);
    });
  }, [target, unsaved, router]);

  const saving = [...forms.values()].some((form) => form.saving);
  return (
    <UnsavedContext value={context}>
      {children}
      <ConfirmDialog
        open={target !== null && unsaved}
        title="Sair sem salvar?"
        confirmLabel="Sair sem salvar"
        cancelLabel="Continuar editando"
        onCancel={() => ask(null)}
        onConfirm={() => {
          for (const form of forms.values()) form.discard();
        }}
      >
        <p>
          {saving
            ? "O que está sendo salvo agora ainda pode ser gravado. O resto do que você mudou nesta página será perdido."
            : "O que você mudou nesta página será perdido."}
        </p>
      </ConfirmDialog>
    </UnsavedContext>
  );
}
