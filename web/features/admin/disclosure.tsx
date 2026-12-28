"use client";

import { type ReactNode, useState } from "react";

/** The content is only created when it is opened, and then it stays, with what was typed. */
export function Disclosure({
  summary,
  children,
}: {
  summary: ReactNode;
  children: ReactNode;
}) {
  const [opened, setOpened] = useState(false);
  return (
    <details
      // It may have been opened before React was there to notice.
      ref={(element) => {
        if (element?.open) setOpened(true);
      }}
      onToggle={(event) => {
        if (event.currentTarget.open) setOpened(true);
      }}
      className="rounded-card bg-surface px-4"
    >
      <summary className="min-h-11 cursor-pointer py-3 font-bold">
        {summary}
      </summary>
      {opened && <div className="flex flex-col gap-6 pb-5">{children}</div>}
    </details>
  );
}
