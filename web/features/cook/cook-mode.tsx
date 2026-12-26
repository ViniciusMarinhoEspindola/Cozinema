"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useEffect, useRef, useState, useSyncExternalStore } from "react";
import { ButtonLink } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { Loading } from "@/components/ui/loading";
import {
  formatServings,
  parseServings,
  SERVINGS_PARAM,
} from "@/features/recipe";
import { startAlarm, unlockSound } from "./alarm";
import { OtherTimers } from "./other-timers";
import { type CookStep, isRinging } from "./session";
import { StepTimer } from "./step-timer";
import { createCookStore } from "./store";
import { useWakeLock } from "./use-wake-lock";

type Recipe = {
  id: string;
  name: string;
  dishName: string;
  servings: number;
  steps: CookStep[];
};

const secondary =
  "min-h-14 cursor-pointer rounded-control bg-white/80 px-5 font-bold";

// What the dialog says before doing something that affects timers that are still counting.
const confirmations = {
  exit: {
    title: "Sair com timer ligado?",
    text: "O tempo continua contando, mas o aviso só toca no modo cozinhar.",
    confirm: "Sair mesmo assim",
  },
  finish: {
    title: "Terminar com timer ligado?",
    text: "Os timers serão apagados.",
    confirm: "Terminar mesmo assim",
  },
  restart: {
    title: "Recomeçar com timer ligado?",
    text: "Você volta ao primeiro passo, e os timers serão apagados.",
    confirm: "Recomeçar mesmo assim",
  },
};
type Leaving = keyof typeof confirmations;

export function CookMode({ recipe }: { recipe: Recipe }) {
  const { steps } = recipe;
  const [store] = useState(() => createCookStore(recipe.id, steps));
  // The server does not know the progress, so it renders the loading state.
  const state = useSyncExternalStore(
    store.subscribe,
    store.getSnapshot,
    () => null,
  );
  const [leaving, setLeaving] = useState<Leaving | null>(null);
  const screenMayTurnOff = useWakeLock();
  const params = useSearchParams();
  const router = useRouter();

  const timers = Object.values(state?.session.timers ?? {});
  const ringing =
    state !== null && timers.some((timer) => isRinging(timer, state.now));
  useEffect(() => (ringing ? startAlarm() : undefined), [ringing]);

  useEffect(() => {
    window.addEventListener("pointerdown", unlockSound);
    window.addEventListener("keydown", unlockSound);
    return () => {
      window.removeEventListener("pointerdown", unlockSound);
      window.removeEventListener("keydown", unlockSound);
    };
  }, []);

  // A new step takes the focus, so the keyboard and the screen reader follow it.
  const heading = useRef<HTMLHeadingElement>(null);
  const shownStep = useRef<number | null>(null);
  const step = state?.session.step ?? null;
  const done = state?.done ?? false;
  useEffect(() => {
    const current = done ? steps.length : step;
    if (shownStep.current !== null && shownStep.current !== current)
      heading.current?.focus();
    shownStep.current = current;
  }, [step, done, steps.length]);

  if (state === null || step === null) {
    return (
      <Loading>
        <div className="min-h-dvh" />
      </Loading>
    );
  }

  const { session, now, origin } = state;
  const servings = parseServings(
    params.get(SERVINGS_PARAM) ?? String(session.servings),
    recipe.servings,
  );
  const recipeHref =
    servings === recipe.servings
      ? `/receitas/${recipe.id}`
      : `/receitas/${recipe.id}?${SERVINGS_PARAM}=${servings}`;

  if (state.done) {
    return (
      <div className="flex min-h-dvh flex-col items-center justify-center gap-5 px-4 text-center">
        <h1 ref={heading} tabIndex={-1} className="text-5xl">
          Prato pronto!
        </h1>
        <p className="text-xl">
          {recipe.dishName}: {recipe.name}
        </p>
        <ButtonLink href="/">Ver outros pratos</ButtonLink>
        <ButtonLink href={recipeHref} variant="secondary">
          Voltar à receita
        </ButtonLink>
      </div>
    );
  }

  const current = steps[step]!;
  const isLast = step === steps.length - 1;
  const go = (target: number) =>
    store.dispatch({ type: "go", step: target }, servings);

  function leave(how: Leaving) {
    setLeaving(null);
    if (how === "exit") router.push(recipeHref);
    else if (how === "finish") store.finish();
    else {
      store.restart();
      heading.current?.focus();
    }
  }
  /** Asks first when there is a timer still counting. */
  function tryToLeave(how: Leaving) {
    if (timers.some((timer) => timer.state === "running")) setLeaving(how);
    else leave(how);
  }

  const finishedSteps = steps.flatMap((_, index) =>
    isRinging(session.timers[index], now) ? [index + 1] : [],
  );
  const confirmation = confirmations[leaving ?? "exit"];

  return (
    <div className="mx-auto flex min-h-dvh max-w-3xl flex-col gap-5 px-4 py-4">
      <div className="flex items-center justify-between gap-3">
        <Link
          href={recipeHref}
          onClick={(event) => {
            event.preventDefault();
            tryToLeave("exit");
          }}
          className="inline-flex min-h-11 items-center rounded-control bg-white/80 px-4 font-bold"
        >
          Sair
        </Link>
        <span className="truncate font-bold">{recipe.dishName}</span>
      </div>
      <div aria-hidden="true" className="flex gap-1">
        {steps.map((_, index) => (
          <span
            key={index}
            className={`h-2 flex-1 rounded-full ${index <= step ? "bg-plum" : "bg-plum/20"}`}
          />
        ))}
      </div>

      {origin === "resumed" && (
        <div className="flex flex-wrap items-center justify-between gap-2">
          <p>Continuando de onde você parou.</p>
          <button
            type="button"
            className={secondary}
            onClick={() => tryToLeave("restart")}
          >
            Recomeçar
          </button>
        </div>
      )}
      {origin === "recipe-changed" && (
        <p>A receita mudou desde a última vez. Voltamos ao primeiro passo.</p>
      )}
      {servings !== recipe.servings && (
        <p className="text-sm">
          Você ajustou para {formatServings(servings)}. Os passos, os tempos e
          os timers são os da receita original, para{" "}
          {formatServings(recipe.servings)}.
        </p>
      )}
      {screenMayTurnOff && (
        <p className="text-sm">
          Este navegador pode apagar a tela. Aumente o tempo de bloqueio do
          aparelho.
        </p>
      )}

      <OtherTimers
        session={session}
        steps={steps}
        now={now}
        onGo={go}
        onSilence={(index) => {
          store.dispatch({ type: "silence", step: index }, servings);
          heading.current?.focus();
        }}
      />
      <p role="alert" className="sr-only">
        {finishedSteps.length > 0 &&
          `Terminou o timer do passo ${finishedSteps.join(" e ")}.`}
      </p>

      <h1
        ref={heading}
        tabIndex={-1}
        className="font-sans text-3xl/tight font-bold sm:text-4xl/tight"
      >
        <span className="mb-3 block text-base font-normal">
          Passo {step + 1} de {steps.length}
        </span>
        {current.text}
      </h1>
      {current.timerSeconds !== null && (
        <StepTimer
          step={current}
          timer={session.timers[step]}
          now={now}
          onAction={(type) => store.dispatch({ type, step }, servings)}
        />
      )}

      <div className="mt-auto flex gap-3 pt-4 pb-[env(safe-area-inset-bottom)]">
        {step > 0 && (
          <button
            type="button"
            className={`flex-1 ${secondary}`}
            onClick={() => go(step - 1)}
          >
            Anterior
          </button>
        )}
        <button
          type="button"
          className="min-h-14 flex-2 cursor-pointer rounded-control bg-plum px-5 font-bold text-white"
          onClick={() => (isLast ? tryToLeave("finish") : go(step + 1))}
        >
          {isLast ? "Terminei" : "Próximo"}
        </button>
      </div>

      <ConfirmDialog
        open={leaving !== null}
        title={confirmation.title}
        confirmLabel={confirmation.confirm}
        cancelLabel="Continuar cozinhando"
        onConfirm={() => leaving && leave(leaving)}
        onCancel={() => setLeaving(null)}
      >
        <p>{confirmation.text}</p>
      </ConfirmDialog>
    </div>
  );
}
