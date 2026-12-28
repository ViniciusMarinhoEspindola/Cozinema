"use client";

import { type ComponentProps, type ReactNode, useId } from "react";
import { type FieldProblem, useEditForm } from "./edit-form";

type FieldTexts = {
  /** Name of the field in the API, which is how it says where the error is. */
  name: string;
  label: string;
  hint?: ReactNode;
  /** What the field accepts, shown when it is broken. */
  rule: string;
  /** Why a valid value may not be allowed now. */
  refused?: string;
  /** For what cannot be the same in two items. */
  taken?: string;
};

const CONTROL =
  "min-h-12 w-full rounded-control border-2 border-control bg-canvas px-3.5 py-2 text-ink aria-invalid:border-accent [input&]:read-only:bg-surface";

export function TextField({
  name,
  label,
  hint,
  rule,
  refused,
  taken,
  ...props
}: FieldTexts & Omit<ComponentProps<"input">, "name">) {
  return (
    <Field {...{ name, label, hint, rule, refused, taken }}>
      {(control) => (
        <input {...props} {...control} name={name} className={CONTROL} />
      )}
    </Field>
  );
}

export function LongTextField({
  name,
  label,
  hint,
  rule,
  refused,
  taken,
  ...props
}: FieldTexts & Omit<ComponentProps<"textarea">, "name">) {
  return (
    <Field {...{ name, label, hint, rule, refused, taken }}>
      {(control) => (
        <textarea
          rows={3}
          {...props}
          {...control}
          name={name}
          className={CONTROL}
        />
      )}
    </Field>
  );
}

export function SelectField({
  name,
  label,
  hint,
  rule,
  refused,
  taken,
  ...props
}: FieldTexts & Omit<ComponentProps<"select">, "name">) {
  return (
    <Field {...{ name, label, hint, rule, refused, taken }}>
      {(control) => (
        <select {...props} {...control} name={name} className={CONTROL} />
      )}
    </Field>
  );
}

/** A question with few answers. Without "defaultValue", the person has to answer. */
export function ChoiceField<T extends string>({
  options,
  defaultValue,
  ...texts
}: FieldTexts & {
  options: readonly { value: T; label: string }[];
  defaultValue?: T;
}) {
  return (
    <Group {...texts}>
      {options.map(({ value, label }) => (
        <Option key={value} label={label}>
          <input
            type="radio"
            name={texts.name}
            value={value}
            required
            defaultChecked={value === defaultValue}
            className="size-5 accent-red"
          />
        </Option>
      ))}
    </Group>
  );
}

/** Any number of answers, even none. */
export function ManyField<T extends string>({
  options,
  defaultValues,
  ...texts
}: FieldTexts & {
  options: readonly { value: T; label: string }[];
  defaultValues: readonly T[];
}) {
  return (
    <Group {...texts}>
      {options.map(({ value, label }) => (
        <Option key={value} label={label}>
          <input
            type="checkbox"
            name={texts.name}
            value={value}
            defaultChecked={defaultValues.includes(value)}
            className="size-5 accent-red"
          />
        </Option>
      ))}
    </Group>
  );
}

export function CheckField({
  name,
  label,
  defaultChecked,
}: {
  name: string;
  label: string;
  defaultChecked: boolean;
}) {
  return (
    <Option label={label}>
      <input
        type="checkbox"
        name={name}
        defaultChecked={defaultChecked}
        className="size-5 accent-red"
      />
    </Option>
  );
}

function Option({ label, children }: { label: string; children: ReactNode }) {
  return (
    <label className="inline-flex min-h-11 cursor-pointer items-center gap-2 self-start">
      {children}
      {label}
    </label>
  );
}

/** Several controls that answer one question. */
export function Group({
  children,
  ...texts
}: FieldTexts & { children: ReactNode }) {
  const { problem, text } = useProblem(texts);
  const id = useId();
  return (
    <fieldset
      data-problem={problem}
      aria-describedby={describedBy(id, texts.hint, problem)}
      className="min-w-0"
    >
      <legend className="font-bold">{texts.label}</legend>
      <Texts id={id} hint={texts.hint} problem={text} />
      <div className="mt-1 flex flex-wrap gap-x-5">{children}</div>
    </fieldset>
  );
}

/** Label, help and error of a control, tied to it for who does not see the screen. */
export function Field({
  children,
  ...texts
}: FieldTexts & {
  children: (control: {
    id: string;
    "aria-describedby": string | undefined;
    "aria-invalid": boolean;
  }) => ReactNode;
}) {
  const { problem, text } = useProblem(texts);
  const id = useId();
  return (
    <div data-problem={problem} className="flex flex-col gap-1">
      <label htmlFor={id} className="font-bold">
        {texts.label}
      </label>
      {children({
        id,
        "aria-describedby": describedBy(id, texts.hint, problem),
        "aria-invalid": problem !== undefined,
      })}
      <Texts id={id} hint={texts.hint} problem={text} />
    </div>
  );
}

function useProblem({ name, rule, refused, taken }: FieldTexts) {
  const problem: FieldProblem | undefined = useEditForm().problems[name];
  const texts = { invalid: rule, refused, taken };
  return { problem, text: problem && (texts[problem] ?? rule) };
}

function describedBy(id: string, hint: ReactNode, problem: unknown) {
  const ids = [problem && `${id}-problem`, hint && `${id}-hint`];
  return ids.filter(Boolean).join(" ") || undefined;
}

function Texts({
  id,
  hint,
  problem,
}: {
  id: string;
  hint: ReactNode;
  problem: string | undefined;
}) {
  return (
    <>
      {problem && (
        <p id={`${id}-problem`} className="font-bold text-accent">
          {problem}
        </p>
      )}
      {hint && (
        <p id={`${id}-hint`} className="text-muted">
          {hint}
        </p>
      )}
    </>
  );
}
