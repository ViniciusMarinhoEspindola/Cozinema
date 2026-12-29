"use client";

import { useRouter } from "next/navigation";
import {
  createContext,
  type ReactNode,
  type SubmitEvent,
  useContext,
  useEffect,
  useLayoutEffect,
  useRef,
  useState,
} from "react";
import { Button, ButtonAnchor } from "@/components/ui/button";
import { write } from "@/lib/api/browser";
import { describeRefusal, FAILED, MAYBE_SAVED } from "./refusals";
import { useVersions } from "./item-page";
import { useUnsaved } from "./unsaved-changes";
import { useExits } from "./use-exits";

/** "invalid" breaks the rule of the field, and "refused" is right but not allowed now. */
export type FieldProblem = "invalid" | "refused" | "taken";

type Feedback = {
  text: string;
  fields: Record<string, FieldProblem>;
  action?: "reload" | "sign-in";
};

/** The focus goes to a problem once, when it appears. */
type Shown = Feedback & { moment: object };

const FormContext = createContext<{
  problems: Record<string, FieldProblem>;
  touch: () => void;
  clearProblem: (name: string) => void;
}>({ problems: {}, touch: () => {}, clearProblem: () => {} });

/**
 * For fields: their problems, "touch" for a change that the browser does not notice, and "clearProblem" for when
 * the text of the problem would be about the old value. The name of a list clears its lines too.
 */
export function useEditForm() {
  return useContext(FormContext);
}

/**
 * Creates or changes one item. The fields keep their own values: they start again when the item has a new
 * version, but never while there is something that was not saved.
 */
export function EditForm<T>({
  path,
  version,
  read,
  takenField,
  submitLabel = "Salvar",
  savedText = "Salvo.",
  savedVersion,
  onSaved,
  children,
}: {
  path: string;
  /** Version that the person is seeing. Without it, the form creates an item. */
  version?: number;
  read: (data: FormData) => { body: unknown } | { invalid: string[] };
  /** Field that cannot be the same in two items. */
  takenField?: string;
  submitLabel?: string;
  savedText?: string;
  /** Version of the item in the answer to a change. */
  savedVersion?: (saved: T) => number | undefined;
  /** Without it, the page is loaded again. */
  onSaved?: (saved: T) => void;
  children: ReactNode;
}) {
  const router = useRouter();
  const container = useRef<HTMLDivElement>(null);
  const message = useRef<HTMLParagraphElement>(null);
  const [dirty, setDirty] = useState(false);
  const [busy, setBusy] = useState(false);
  const [round, setRound] = useState(0);
  const [feedback, setFeedback] = useState<Shown | null>(null);
  // Version that the fields started from.
  const [shown, setShown] = useState(version);
  const versions = useVersions(path);
  const isBehind =
    version !== undefined && versions.latest(version) !== version;
  // The fields started from a page without what this person saved last, because it could not be loaded again.
  // Then a save is a conflict: it would undo the last one.
  const [outdated, setOutdated] = useState(isBehind);
  if (
    version !== undefined &&
    shown !== version &&
    // One that this person already replaced is not news.
    !isBehind &&
    !dirty &&
    !busy
  ) {
    setShown(version);
    setOutdated(false);
  }
  // The last try to save had no answer.
  const [unanswered, setUnanswered] = useState(false);

  // To know, when an answer arrives, if the person discarded the form before it.
  const discards = useRef(0);
  const exits = useExits();
  const isLeaving = useUnsaved(
    dirty ? { saving: busy, discard: startAgain } : null,
  );

  const moment = feedback?.moment;
  useEffect(() => {
    if (!moment) return;
    const field = container.current?.querySelector<HTMLElement>(
      "[data-problem] :is(input:not([type=hidden]), select, textarea, button)",
    );
    (field ?? message.current)?.focus();
  }, [moment]);

  // Next.js keeps the page when the person leaves, and an old message would be there on the way back.
  useLayoutEffect(() => () => setFeedback(null), []);

  function show(news: Feedback) {
    setFeedback({ ...news, moment: {} });
  }

  function touch() {
    setDirty(true);
    setFeedback((current) =>
      current && Object.keys(current.fields).length === 0 ? null : current,
    );
  }

  function clearProblem(name: string) {
    setFeedback((current) => {
      if (!current) return current;
      const fields = Object.entries(current.fields).filter(
        ([field]) => field !== name && !field.startsWith(`${name}[`),
      );
      return { ...current, fields: Object.fromEntries(fields) };
    });
  }

  function startAgain() {
    discards.current += 1;
    setDirty(false);
    setFeedback(null);
    setUnanswered(false);
    setOutdated(isBehind);
    setRound((current) => current + 1);
  }

  async function submit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const form = event.currentTarget;
    const input = read(new FormData(form));
    const invalid = [
      ...invalidFields(form),
      ...("invalid" in input ? input.invalid : []),
    ];
    if (invalid.length > 0 || "invalid" in input) {
      show(refusal("invalid_request", invalid, takenField));
      return;
    }

    const [discardsBefore, exitsBefore] = [discards.current, exits.current];
    const replaces =
      shown === undefined || outdated ? shown : versions.latest(shown);
    setBusy(true);
    const result = await write<T>(
      replaces === undefined ? "POST" : "PUT",
      replaces === undefined ? path : `${path}?version=${replaces}`,
      input.body,
    );
    setBusy(false);
    const discarded = discards.current !== discardsBefore;
    const left = discarded || exits.current !== exitsBefore;
    if (result.status === "ok") {
      if (replaces !== undefined)
        versions.move(replaces, savedVersion?.(result.data));
      // What is there now was typed after.
      if (!discarded) {
        setDirty(false);
        if (replaces === undefined) setRound((current) => current + 1);
      }
    }
    if (left) {
      // Where the person is now may show this item.
      router.refresh();
      return;
    }
    setUnanswered(result.status === "failed");
    switch (result.status) {
      case "ok":
        show({ text: savedText, fields: {} });
        if (onSaved && !isLeaving()) onSaved(result.data);
        else router.refresh();
        return;
      case "refused":
        show({
          ...refusal(result.code, result.fields, takenField),
          ...(unanswered &&
            result.code === "edit_conflict" && { text: MAYBE_SAVED }),
        });
        // The page is behind: it does not show the equal item, which may be of an attempt whose answer was lost,
        // or what made the change not allowed.
        if (
          (result.code === "already_exists" && !onSaved) ||
          result.code === "invalid_state"
        )
          router.refresh();
        return;
      case "signed-out":
        show({
          text: "Sua sessão terminou. Entre de novo em outra aba, volte aqui e salve.",
          fields: {},
          action: "sign-in",
        });
        return;
      case "failed":
        show({ text: FAILED, fields: {} });
    }
  }

  return (
    <div ref={container}>
      <FormContext
        value={{ problems: feedback?.fields ?? {}, touch, clearProblem }}
      >
        <form
          key={`${shown}:${round}`}
          noValidate
          onSubmit={submit}
          onChange={touch}
        >
          <fieldset disabled={busy} className="flex min-w-0 flex-col gap-5">
            {children}
            <Button type="submit" className="self-start">
              {busy ? "Salvando…" : submitLabel}
            </Button>
          </fieldset>
        </form>
      </FormContext>
      {feedback && (
        <div className="mt-4 flex flex-col items-start gap-3">
          <p ref={message} tabIndex={-1} className="font-bold">
            {feedback.text}
          </p>
          {feedback.action === "reload" && (
            <Button
              variant="secondary"
              onClick={() => {
                startAgain();
                router.refresh();
              }}
            >
              Recarregar e perder o que digitei
            </Button>
          )}
          {feedback.action === "sign-in" && (
            <ButtonAnchor variant="secondary" href="/entrar" target="_blank">
              Entrar em outra aba
            </ButtonAnchor>
          )}
        </div>
      )}
    </div>
  );
}

function refusal(code: string, names: string[], takenField?: string): Feedback {
  const problem = code === "invalid_state" ? "refused" : "invalid";
  const taken = code === "already_exists" && takenField;
  return {
    text: describeRefusal(code),
    fields: taken
      ? { [takenField]: "taken" }
      : Object.fromEntries(names.map((name) => [name, problem])),
    action: code === "edit_conflict" ? "reload" : undefined,
  };
}

/** What the browser already knows that is wrong, by the attributes of each field. */
function invalidFields(form: HTMLFormElement): string[] {
  return Array.from(form.elements).flatMap((element) =>
    (element instanceof HTMLInputElement ||
      element instanceof HTMLSelectElement ||
      element instanceof HTMLTextAreaElement) &&
    element.name &&
    !element.validity.valid
      ? [element.name]
      : [],
  );
}
