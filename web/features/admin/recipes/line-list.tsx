"use client";

import { type ReactNode, useLayoutEffect, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { useEditForm } from "../edit-form";

type Line<T> = { key: number; value: T | undefined };

/**
 * Lines of a recipe, in order. Each one keeps its own fields when it moves, and only their names change, because
 * the API knows a line by its place.
 */
export function LineList<T>({
  name,
  title,
  hint,
  itemLabel,
  max,
  values,
  children,
}: {
  /** Name of the list in the API. */
  name: string;
  title: string;
  hint: string;
  /** For one line, such as "Passo". */
  itemLabel: string;
  max: number;
  values: readonly T[];
  /** Fields of a line. Without a value, it was just added. */
  children: (value: T | undefined, index: number) => ReactNode;
}) {
  const { touch, clearProblem } = useEditForm();
  const [lines, setLines] = useState<Line<T>[]>(() =>
    values.map((value, key) => ({ key, value })),
  );
  const [nextKey, setNextKey] = useState(values.length);
  const [news, setNews] = useState("");
  const container = useRef<HTMLElement>(null);
  // The browser drops the focus of what moves or goes away.
  const focusNext = useRef<string | null>(null);

  useLayoutEffect(() => {
    if (focusNext.current === null) return;
    container.current
      ?.querySelector<HTMLElement>(`[data-line-action="${focusNext.current}"]`)
      ?.focus();
    focusNext.current = null;
  }, [lines]);

  function change(next: Line<T>[], text: string, focus: string | null) {
    focusNext.current = focus;
    setLines(next);
    setNews(text);
    touch();
    // They are named by place, so they would show in another line.
    clearProblem(name);
  }

  function add() {
    change([...lines, { key: nextKey, value: undefined }], "", null);
    setNextKey(nextKey + 1);
  }

  function move(index: number, by: -1 | 1) {
    const to = index + by;
    const line = lines[index];
    const other = lines[to];
    if (!line || !other) return;
    const next = [...lines];
    next[index] = other;
    next[to] = line;
    change(
      next,
      `${itemLabel} ${index + 1} agora é o ${to + 1}.`,
      `${line.key}:${by}`,
    );
  }

  function remove(index: number) {
    change(
      lines.filter((_, other) => other !== index),
      `${itemLabel} ${index + 1} removido.`,
      "add",
    );
  }

  return (
    <section ref={container} className="flex flex-col gap-3">
      <h2 className="text-2xl">{title}</h2>
      <p className="text-muted">{hint}</p>
      <ol className="flex flex-col gap-3">
        {lines.map(({ key, value }, index) => (
          <li key={key}>
            <fieldset className="flex min-w-0 flex-col gap-4 rounded-card bg-surface p-4">
              <legend className="float-left font-bold">
                {itemLabel} {index + 1}
              </legend>
              {children(value, index)}
              <div className="flex flex-wrap gap-2">
                <LineButton
                  action={`${key}:-1`}
                  label={`Subir ${itemLabel.toLowerCase()} ${index + 1}`}
                  disabled={index === 0}
                  onClick={() => move(index, -1)}
                >
                  Subir
                </LineButton>
                <LineButton
                  action={`${key}:1`}
                  label={`Descer ${itemLabel.toLowerCase()} ${index + 1}`}
                  disabled={index === lines.length - 1}
                  onClick={() => move(index, 1)}
                >
                  Descer
                </LineButton>
                <LineButton
                  action={`${key}:remove`}
                  label={`Remover ${itemLabel.toLowerCase()} ${index + 1}`}
                  onClick={() => remove(index)}
                >
                  Remover
                </LineButton>
              </div>
            </fieldset>
          </li>
        ))}
      </ol>
      <p role="status" className="sr-only">
        {news}
      </p>
      {lines.length < max ? (
        <Button
          variant="secondary"
          className="self-start"
          data-line-action="add"
          onClick={add}
        >
          Adicionar {itemLabel.toLowerCase()}
        </Button>
      ) : (
        <p data-line-action="add" tabIndex={-1} className="text-muted">
          Este é o máximo: {max}.
        </p>
      )}
    </section>
  );
}

/** "aria-disabled" instead of "disabled", which would drop the focus when the line gets to an end. */
function LineButton({
  action,
  label,
  disabled = false,
  onClick,
  children,
}: {
  action: string;
  label: string;
  disabled?: boolean;
  onClick: () => void;
  children: string;
}) {
  return (
    <button
      type="button"
      data-line-action={action}
      aria-label={label}
      aria-disabled={disabled}
      onClick={() => {
        if (!disabled) onClick();
      }}
      className="min-h-11 cursor-pointer rounded-control border-2 border-control px-4 font-bold aria-disabled:cursor-default aria-disabled:opacity-40"
    >
      {children}
    </button>
  );
}
