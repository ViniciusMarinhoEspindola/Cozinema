import { useRef } from "react";
import { formatAgo, formatClock } from "./clock";
import {
  type CookAction,
  type CookStep,
  remainingMs,
  type Timer,
} from "./session";

type TimerAction = Exclude<CookAction["type"], "go">;

function mainAction(
  timer: Timer | undefined,
): [label: string, action: TimerAction] {
  if (!timer) return ["Iniciar timer", "start"];
  if (timer.state === "paused") return ["Continuar", "start"];
  if (timer.state === "running") return ["Pausar", "pause"];
  return timer.silenced ? ["Zerar", "reset"] : ["Parar aviso", "silence"];
}

const button = "min-h-12 cursor-pointer rounded-control px-5 py-3 font-bold";
const primary = `${button} bg-plum text-white`;
const secondary = `${button} border-2 border-plum`;

/** Timer of the step on the screen. */
export function StepTimer({
  step,
  timer,
  now,
  onAction,
}: {
  step: CookStep;
  timer: Timer | undefined;
  now: number;
  onAction: (type: TimerAction) => void;
}) {
  // Always the same button, so the focus stays on it when the state changes.
  const main = useRef<HTMLButtonElement>(null);
  const [label, action] = mainAction(timer);
  const finished = timer?.state === "finished";
  const ago = finished ? formatAgo(now - timer.endedAt) : "";

  return (
    <section
      aria-label="Timer deste passo"
      className="rounded-hero bg-white/80 p-5 text-center"
    >
      <p className="font-display text-7xl tabular-nums">
        {formatClock(remainingMs(timer, step, now))}
      </p>
      {finished && (
        <p className="mt-1 text-xl font-bold">Tempo encerrado {ago}</p>
      )}
      <div className="mt-4 flex flex-wrap justify-center gap-3">
        <button
          ref={main}
          type="button"
          className={primary}
          onClick={() => onAction(action)}
        >
          {label}
        </button>
        {timer && action !== "reset" && (
          <button
            type="button"
            className={secondary}
            onClick={() => {
              onAction("reset");
              main.current?.focus();
            }}
          >
            Zerar
          </button>
        )}
      </div>
    </section>
  );
}
