"use client";

import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { readNow } from "@/lib/api/browser";
import type { PagedList } from "@/lib/api/client";
import { useEditForm } from "./edit-form";
import { Field, Group } from "./fields";

type Item = { id: string; name: string };

/** Finds an item by its name, in a list that is too long to show. */
export function ItemPicker<T extends Item>({
  name,
  label,
  hint = "Digite parte do nome.",
  rule,
  refusedChoice,
  path,
  describe,
  selected,
  selectedDetail = "",
  startsFocused = false,
  onSelect,
}: {
  name: string;
  label: string;
  hint?: string;
  rule: string;
  /** Error of the chosen item, for example when someone deleted it. */
  refusedChoice: string;
  /** Address of the list in the API. */
  path: string;
  /** Tells apart items with the same name. */
  describe: (item: T) => string;
  selected: Item | null;
  /** The same text as "describe", when it is known. */
  selectedDetail?: string;
  /** For a field that the person just asked for. */
  startsFocused?: boolean;
  onSelect: (item: T | null) => void;
}) {
  const { touch, clearProblem } = useEditForm();
  const [changed, setChanged] = useState(false);

  function select(item: T | null) {
    setChanged(true);
    clearProblem(name);
    touch();
    onSelect(item);
  }

  return selected ? (
    <Group name={name} label={label} rule={refusedChoice}>
      <input type="hidden" name={name} value={selected.id} />
      <div className="flex w-full flex-wrap items-center justify-between gap-3">
        <span className="min-w-0 break-words">
          {selected.name} <span className="text-muted">{selectedDetail}</span>
        </span>
        <Button
          variant="secondary"
          // The button that had the focus is gone.
          autoFocus={changed}
          aria-label={`Trocar ${label.toLowerCase()}: ${selected.name}`}
          onClick={() => select(null)}
        >
          Trocar
        </Button>
      </div>
    </Group>
  ) : (
    <Search<T>
      {...{ name, label, hint, rule, path, describe }}
      focus={changed || startsFocused}
      onPick={select}
    />
  );
}

function Search<T extends Item>({
  name,
  label,
  hint,
  rule,
  path,
  describe,
  focus,
  onPick,
}: {
  name: string;
  label: string;
  hint: string;
  rule: string;
  path: string;
  describe: (item: T) => string;
  focus: boolean;
  onPick: (item: T) => void;
}) {
  const [text, setText] = useState("");
  const [found, setFound] = useState<{
    text: string;
    list: PagedList<T> | null;
  }>();
  const wanted = text.trim();

  useEffect(() => {
    if (!wanted) return;
    const search = new AbortController();
    // Waits for a pause in the typing.
    const timer = setTimeout(async () => {
      const list = await readNow<PagedList<T>>(
        `${path}?${new URLSearchParams({ q: wanted, pageSize: "10" })}`,
        search.signal,
      );
      if (!search.signal.aborted) setFound({ text: wanted, list });
    }, 300);
    return () => {
      clearTimeout(timer);
      search.abort();
    };
  }, [wanted, path]);

  const current = wanted && found?.text === wanted ? found : undefined;
  return (
    <div className="flex flex-col gap-2">
      <Field name={name} label={label} rule={rule} hint={hint}>
        {(control) => (
          <input
            {...control}
            type="search"
            autoComplete="off"
            maxLength={100}
            autoFocus={focus}
            value={text}
            onChange={(event) => setText(event.target.value)}
            onKeyDown={(event) => {
              // Would send the whole form.
              if (event.key === "Enter") event.preventDefault();
            }}
            className="min-h-12 w-full rounded-control border-2 border-control bg-canvas px-3.5 text-ink"
          />
        )}
      </Field>
      <p role="status" className="text-muted empty:hidden">
        {describeSearch(wanted, current)}
      </p>
      <ul className="flex flex-col gap-2">
        {current?.list?.items.map((item) => (
          <li key={item.id}>
            <Button
              variant="secondary"
              className="w-full flex-wrap gap-x-2"
              onClick={() => onPick(item)}
            >
              {item.name}{" "}
              <span className="font-normal text-muted">{describe(item)}</span>
            </Button>
          </li>
        ))}
      </ul>
    </div>
  );
}

function describeSearch(
  wanted: string,
  found: { list: PagedList<Item> | null } | undefined,
) {
  if (!wanted) return "";
  if (!found) return "Buscando…";
  if (!found.list) return "Não foi possível buscar agora. Tente de novo.";
  const { total, items } = found.list;
  if (total === 0) return "Nada encontrado.";
  return total > items.length
    ? `Mostrando ${items.length} de ${total}. Digite mais para achar.`
    : `${total} ${total === 1 ? "encontrado" : "encontrados"}.`;
}
