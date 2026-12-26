import type { ReactNode } from "react";

/** Highlighted block for a message and its action, such as "nothing found". */
export function Panel({ children }: { children: ReactNode }) {
  return (
    <div className="flex flex-col items-start gap-3 rounded-card bg-surface p-6">
      {children}
    </div>
  );
}
