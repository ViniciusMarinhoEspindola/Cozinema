"use client";

import { redirect, useRouter } from "next/navigation";
import {
  createContext,
  type ReactNode,
  useContext,
  useLayoutEffect,
  useMemo,
  useState,
} from "react";
import { Button, ButtonAnchor } from "@/components/ui/button";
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

type Refusal = { item: string; text: string };

const RefusalContext = createContext<{
  refusal: Refusal | undefined;
  keepRefusal: (refusal: Refusal | undefined) => void;
}>({ refusal: undefined, keepRefusal: () => {} });

/**
 * Why the last action was refused. The page is loaded again after it, and what is there now may not have that
 * action, so the explanation cannot be only next to the button.
 */
export function useRefusal() {
  return useContext(RefusalContext);
}

/** Page of one item. When it cannot be loaded again, what was there stays, with what was typed. */
export function ItemPage({
  signIn,
  problem,
  children = null,
}: {
  /** Address of the login that comes back to this page. */
  signIn: string;
  /** Why there is no content. */
  problem?: "unavailable" | "signed-out";
  children?: ReactNode;
}) {
  const router = useRouter();
  const [kept, setKept] = useState(children);
  if (!problem && kept !== children) setKept(children);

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

  const [refusal, keepRefusal] = useState<Refusal>();
  const refusals = useMemo(() => ({ refusal, keepRefusal }), [refusal]);
  // Next.js keeps the page when the person leaves, and an old refusal would be there on the way back.
  useLayoutEffect(() => () => keepRefusal(undefined), []);

  if (kept === null) {
    if (problem === "signed-out") redirect(signIn);
    return <Unavailable />;
  }
  return (
    <VersionsContext value={versions}>
      {problem && (
        <div
          role="alert"
          className="mb-6 flex flex-col items-start gap-3 rounded-card bg-surface p-4"
        >
          <p>
            {problem === "signed-out"
              ? "Sua sessão terminou. O que você digitou continua aqui. Entre de novo em outra aba e atualize."
              : "Não foi possível atualizar esta página. O que você digitou continua aqui."}
          </p>
          {problem === "signed-out" && (
            <ButtonAnchor variant="secondary" href="/entrar" target="_blank">
              Entrar em outra aba
            </ButtonAnchor>
          )}
          <Button variant="secondary" onClick={() => router.refresh()}>
            Atualizar
          </Button>
        </div>
      )}
      <RefusalContext value={refusals}>{kept}</RefusalContext>
    </VersionsContext>
  );
}
