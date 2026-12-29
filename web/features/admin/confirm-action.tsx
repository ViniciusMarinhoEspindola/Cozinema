"use client";

import { useRouter } from "next/navigation";
import { type ReactNode, useLayoutEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { write } from "@/lib/api/browser";
import { useRefusal, useVersions } from "./item-page";
import { describeRefusal, FAILED } from "./refusals";
import { useExits } from "./use-exits";

/** A button that asks before doing something to the item as the person is seeing it. */
export function ConfirmAction<T>({
  method,
  item,
  action = "",
  onlyAsSeen = false,
  variant = "secondary",
  version,
  label,
  title,
  confirmLabel,
  cancelLabel = "Cancelar",
  refusals = {},
  goTo,
  savedVersion,
  children,
}: {
  method: "POST" | "DELETE";
  /** Address of the item in the API. */
  item: string;
  /** What to do to it, in the end of the address. */
  action?: string;
  /** For what confirms the texts on the page: it waits for the page to have what was just saved. */
  onlyAsSeen?: boolean;
  variant?: "primary" | "secondary";
  version: number;
  label: string;
  title: string;
  confirmLabel: string;
  cancelLabel?: string;
  /** Better explanations for some codes of the API. */
  refusals?: Record<string, string>;
  /** Where to go after it. Without it, the page is loaded again. */
  goTo?: string;
  /** Version of the item in the answer, when it still exists. */
  savedVersion?: (saved: T) => number | undefined;
  children: ReactNode;
}) {
  const router = useRouter();
  const versions = useVersions(item);
  const waiting = onlyAsSeen && versions.latest(version) !== version;
  const exits = useExits();
  const { keepRefusal } = useRefusal();
  /** The version on the page when the person was asked. */
  const [asked, setAsked] = useState<number>();
  // If someone else changed the item, the page behind the question is not what the person saw anymore.
  const asking =
    asked !== undefined && versions.latest(asked) === versions.latest(version);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  // Next.js keeps the page when the person leaves, and an old error would be there on the way back.
  useLayoutEffect(
    () => () => {
      setAsked(undefined);
      setError("");
    },
    [],
  );

  async function run() {
    const exitsBefore = exits.current;
    const latest = versions.latest(version);
    setAsked(undefined);
    setBusy(true);
    setError("");
    keepRefusal(undefined);
    const result = await write<T>(method, `${item}${action}?version=${latest}`);
    setBusy(false);
    if (result.status === "ok")
      versions.move(latest, savedVersion?.(result.data));
    if (exits.current !== exitsBefore) {
      // Where the person is now may show this item.
      router.refresh();
      return;
    }
    if (result.status === "refused") {
      const text = refusals[result.code] ?? describeRefusal(result.code);
      setError(text);
      keepRefusal({ item, text });
      // Shows what changed, so trying again is a decision about what is there now.
      if (["edit_conflict", "invalid_state", "not_found"].includes(result.code))
        router.refresh();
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
        variant={variant}
        disabled={busy || waiting}
        onClick={() => setAsked(version)}
      >
        {label}
      </Button>
      <p role="alert" className="font-bold text-accent empty:hidden">
        {error}
      </p>
      <ConfirmDialog
        open={asking && !waiting}
        title={title}
        confirmLabel={confirmLabel}
        cancelLabel={cancelLabel}
        onCancel={() => setAsked(undefined)}
        onConfirm={run}
      >
        {children}
      </ConfirmDialog>
    </div>
  );
}
