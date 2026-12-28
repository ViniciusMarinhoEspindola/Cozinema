"use client";

import { useRouter } from "next/navigation";
import { type ReactNode, useState } from "react";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { write } from "@/lib/api/browser";
import { describeRefusal, FAILED } from "./refusals";

/** A button that asks before doing something to the item as the person is seeing it. */
export function ConfirmAction({
  method,
  path,
  version,
  label,
  title,
  confirmLabel,
  cancelLabel = "Cancelar",
  refusals = {},
  goTo,
  children,
}: {
  method: "POST" | "DELETE";
  path: string;
  version: number;
  label: string;
  title: string;
  confirmLabel: string;
  cancelLabel?: string;
  /** Better explanations for some codes of the API. */
  refusals?: Record<string, string>;
  /** Where to go after it. Without it, the page is loaded again. */
  goTo?: string;
  children: ReactNode;
}) {
  const router = useRouter();
  const [asking, setAsking] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  async function run() {
    setAsking(false);
    setBusy(true);
    setError("");
    const result = await write(method, `${path}?version=${version}`);
    setBusy(false);
    if (result.status === "refused") {
      setError(refusals[result.code] ?? describeRefusal(result.code));
      // Shows what changed, so trying again is a decision about what is there now.
      if (result.code === "edit_conflict") router.refresh();
    } else if (result.status === "signed-out") {
      setError("Sua sessão terminou. Entre de novo.");
    } else if (result.status === "failed") {
      setError(FAILED);
    } else if (goTo) {
      router.push(goTo);
    } else {
      router.refresh();
    }
  }

  return (
    <div className="flex flex-col items-start gap-2">
      <Button
        variant="secondary"
        disabled={busy}
        onClick={() => setAsking(true)}
      >
        {label}
      </Button>
      <p role="alert" className="font-bold text-accent empty:hidden">
        {error}
      </p>
      <ConfirmDialog
        open={asking}
        title={title}
        confirmLabel={confirmLabel}
        cancelLabel={cancelLabel}
        onCancel={() => setAsking(false)}
        onConfirm={run}
      >
        {children}
      </ConfirmDialog>
    </div>
  );
}
