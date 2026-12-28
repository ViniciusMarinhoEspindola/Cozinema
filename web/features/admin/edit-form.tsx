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
import { describeRefusal, FAILED } from "./refusals";
import { UnsavedGuard } from "./unsaved-guard";

/** "invalid" breaks the rule of the field, and "refused" is right but not allowed now. */
export type FieldProblem = "invalid" | "refused" | "taken";

type Feedback = {
  text: string;
  fields: Record<string, FieldProblem>;
  action?: "reload" | "sign-in";
};

const FormContext = createContext<{
  problems: Record<string, FieldProblem>;
  touch: () => void;
  moveVersion: (from: number, to: number) => void;
}>({ problems: {}, touch: () => {}, moveVersion: () => {} });

/**
 * For fields: their problems, and "touch" for a change that the browser does not notice. For an action on the
 * same item: "moveVersion", so the form does not take the change of this person for one of someone else.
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
  above,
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
  /** Actions on the same item, outside the form. */
  above?: ReactNode;
  children: ReactNode;
}) {
  const router = useRouter();
  const container = useRef<HTMLDivElement>(null);
  const message = useRef<HTMLParagraphElement>(null);
  const [dirty, setDirty] = useState(false);
  const [busy, setBusy] = useState(false);
  const [round, setRound] = useState(0);
  const [feedback, setFeedback] = useState<Feedback | null>(null);
  // What the next save replaces. After a save it is ahead of the page, which still has to be loaded again.
  const [seen, setSeen] = useState(version);
  // What the fields started from.
  const [shown, setShown] = useState(version);
  // Replaced by this person. The page may still bring one of them, and it is not news.
  const [replaced, setReplaced] = useState<number[]>([]);
  if (
    version !== undefined &&
    shown !== version &&
    !replaced.includes(version) &&
    !dirty &&
    !busy
  ) {
    setShown(version);
    setSeen(version);
  }

  useEffect(() => {
    if (!feedback) return;
    const field = container.current?.querySelector<HTMLElement>(
      "[data-problem] :is(input:not([type=hidden]), select, textarea, button)",
    );
    (field ?? message.current)?.focus();
  }, [feedback]);

  // Next.js keeps the page when the person leaves, and an old message would be there on the way back.
  useLayoutEffect(() => () => setFeedback(null), []);

  function touch() {
    setDirty(true);
    setFeedback((current) =>
      current && Object.keys(current.fields).length === 0 ? null : current,
    );
  }

  function moveVersion(from: number, to: number) {
    if (from === to) return;
    setReplaced((current) => [...current, from]);
    setSeen((current) => (current === from ? to : current));
  }

  function startAgain() {
    setDirty(false);
    setFeedback(null);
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
      setFeedback(refusal("invalid_request", invalid, takenField));
      return;
    }

    setBusy(true);
    const result = await write<T>(
      version === undefined ? "POST" : "PUT",
      version === undefined ? path : `${path}?version=${seen}`,
      input.body,
    );
    setBusy(false);
    switch (result.status) {
      case "ok":
        setDirty(false);
        if (seen === undefined) setRound((current) => current + 1);
        else moveVersion(seen, savedVersion?.(result.data) ?? seen);
        setFeedback({ text: savedText, fields: {} });
        if (onSaved) onSaved(result.data);
        else router.refresh();
        return;
      case "refused":
        setFeedback(refusal(result.code, result.fields, takenField));
        // Shows the equal one, which may be of an attempt whose answer was lost.
        if (result.code === "already_exists" && !takenField) router.refresh();
        return;
      case "signed-out":
        setFeedback({
          text: "Sua sessão terminou. Entre de novo em outra aba, volte aqui e salve.",
          fields: {},
          action: "sign-in",
        });
        return;
      case "failed":
        setFeedback({ text: FAILED, fields: {} });
    }
  }

  return (
    <div ref={container}>
      <FormContext
        value={{ problems: feedback?.fields ?? {}, touch, moveVersion }}
      >
        {above && <div className="mb-6 empty:hidden">{above}</div>}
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
      {dirty && <UnsavedGuard onDiscard={startAgain} />}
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
