"use client";

import { type ReactNode, useEffect, useId, useRef } from "react";
import { Button } from "./button";

/** The browser traps the focus, closes with Esc and gives the focus back. */
export function ConfirmDialog({
  open,
  title,
  children,
  confirmLabel,
  cancelLabel,
  onConfirm,
  onCancel,
}: {
  open: boolean;
  title: string;
  children: ReactNode;
  confirmLabel: string;
  cancelLabel: string;
  onConfirm: () => void;
  onCancel: () => void;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  const titleId = useId();

  useEffect(() => {
    const dialog = ref.current;
    if (!open || !dialog) return;
    dialog.showModal();
    return () => dialog.close();
  }, [open]);

  return (
    <dialog
      ref={ref}
      aria-labelledby={titleId}
      onCancel={(event) => {
        event.preventDefault();
        onCancel();
      }}
      className="m-auto [--focus-ring:var(--color-accent)] w-[min(26rem,calc(100%-2rem))] rounded-card bg-canvas p-6 text-ink backdrop:bg-plum/60"
    >
      <h2 id={titleId} className="mb-3 text-2xl">
        {title}
      </h2>
      <div className="mb-5">{children}</div>
      <div className="flex flex-col gap-3">
        <Button onClick={onCancel}>{cancelLabel}</Button>
        <Button variant="secondary" onClick={onConfirm}>
          {confirmLabel}
        </Button>
      </div>
    </dialog>
  );
}
