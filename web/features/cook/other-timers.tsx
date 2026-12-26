import { formatAgo, formatClock } from "./clock";
import { type CookSession, type CookStep, remainingMs } from "./session";

/** Timers of the other steps. The one of the current step is already on the screen, larger. */
export function OtherTimers({
  session,
  steps,
  now,
  onGo,
  onSilence,
}: {
  session: CookSession;
  steps: readonly CookStep[];
  now: number;
  onGo: (step: number) => void;
  onSilence: (step: number) => void;
}) {
  const timers = steps.flatMap((step, index) => {
    const timer = session.timers[index];
    const hidden =
      index === session.step ||
      !timer ||
      (timer.state === "finished" && timer.silenced);
    return hidden ? [] : [{ step, index, timer }];
  });
  if (timers.length === 0) return null;

  return (
    <ul aria-label="Timers de outros passos" className="flex flex-wrap gap-2">
      {timers.map(({ step, index, timer }) => (
        <li
          key={index}
          className={`flex rounded-control ${timer.state === "finished" ? "bg-red text-white" : "bg-white/80"}`}
        >
          <button
            type="button"
            onClick={() => onGo(index)}
            className="min-h-12 cursor-pointer px-4 text-left font-bold tabular-nums"
          >
            Passo {index + 1}:{" "}
            {timer.state === "finished"
              ? `terminou ${formatAgo(now - timer.endedAt)}`
              : formatClock(remainingMs(timer, step, now))}
            {timer.state === "paused" && " (pausado)"}
          </button>
          {timer.state === "finished" && (
            <button
              type="button"
              onClick={() => onSilence(index)}
              aria-label={`Parar aviso do passo ${index + 1}`}
              className="min-h-12 cursor-pointer border-l border-white/60 px-4 font-bold"
            >
              Parar
            </button>
          )}
        </li>
      ))}
    </ul>
  );
}
