import Link from "next/link";
import type { ComponentProps } from "react";

type Variant = "primary" | "secondary";

const variants: Record<Variant, string> = {
  primary: "bg-red text-white",
  secondary: "border-2 border-control bg-canvas text-ink",
};

function classes(variant: Variant, className = "") {
  return `inline-flex min-h-12 cursor-pointer items-center justify-center rounded-control px-5 py-3 text-center font-bold disabled:cursor-default disabled:opacity-50 ${variants[variant]} ${className}`;
}

export function Button({
  variant = "primary",
  type = "button",
  className,
  ...props
}: ComponentProps<"button"> & { variant?: Variant }) {
  return (
    <button type={type} className={classes(variant, className)} {...props} />
  );
}

/** Looks like a button, but goes to another page. */
export function ButtonLink({
  variant = "primary",
  className,
  ...props
}: ComponentProps<typeof Link> & { variant?: Variant }) {
  return <Link className={classes(variant, className)} {...props} />;
}

/** The same look, for an address that is not a page, such as a file or the login. */
export function ButtonAnchor({
  variant = "primary",
  className,
  ...props
}: ComponentProps<"a"> & { variant?: Variant }) {
  return <a className={classes(variant, className)} {...props} />;
}
