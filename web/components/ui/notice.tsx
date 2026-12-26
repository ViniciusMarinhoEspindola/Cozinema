import type { ReactNode } from "react";

/** Something the person must know before going on, such as alcohol in the recipe. */
export function Notice({ children }: { children: ReactNode }) {
  return (
    <div className="on-color rounded-control bg-warning px-4 py-3">
      {children}
    </div>
  );
}
