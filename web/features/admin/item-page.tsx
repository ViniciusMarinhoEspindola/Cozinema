"use client";

import { useRouter } from "next/navigation";
import {
  createContext,
  type ReactNode,
  useContext,
  useMemo,
  useState,
} from "react";
import { Button } from "@/components/ui/button";
import { Unavailable } from "@/components/ui/unavailable";

/** By the address of each item, which version came after which, when it was this person who changed it. */
type Moves = Record<string, Record<number, number>>;

export function latestVersion(moves: Moves, item: string, version: number) {
  let latest = version;
  for (;;) {
    const next = moves[item]?.[latest];
    if (next === undefined) return latest;
    latest = next;
  }
}

const VersionsContext = createContext<{
  moves: Moves;
  move: (item: string, from: number, to: number | undefined) => void;
}>({ moves: {}, move: () => {} });

/**
 * Versions are in the page, and it only has the new ones after it is loaded again. Until then, this is how the
 * forms and the actions know about a change of the person, and do not take it for one of someone else.
 */
export function useVersions(item: string) {
  const { moves, move } = useContext(VersionsContext);
  return {
    latest: (version: number) => latestVersion(moves, item, version),
    move: (from: number, to: number | undefined) => move(item, from, to),
  };
}

/** Page of one item. When it cannot be loaded again, what was there stays, with what was typed. */
export function ItemPage({
  children,
}: {
  /** Null when the API did not answer. */
  children: ReactNode | null;
}) {
  const router = useRouter();
  const [kept, setKept] = useState(children);
  if (children !== null && kept !== children) setKept(children);

  const [moves, setMoves] = useState<Moves>({});
  const versions = useMemo(
    () => ({
      moves,
      move(item: string, from: number, to: number | undefined) {
        if (to === undefined || to === from) return;
        setMoves((current) => ({
          ...current,
          [item]: { ...current[item], [from]: to },
        }));
      },
    }),
    [moves],
  );

  if (kept === null) return <Unavailable />;
  return (
    <VersionsContext value={versions}>
      {children === null && (
        <div
          role="alert"
          className="mb-6 flex flex-col items-start gap-3 rounded-card bg-surface p-4"
        >
          <p>
            Não foi possível atualizar esta página. O que você digitou continua
            aqui.
          </p>
          <Button variant="secondary" onClick={() => router.refresh()}>
            Atualizar
          </Button>
        </div>
      )}
      {kept}
    </VersionsContext>
  );
}
