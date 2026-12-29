"use client";

import { usePathname } from "next/navigation";
import { ChipLink } from "@/components/ui/chip-link";

const sections = [
  { href: "/admin/obras", label: "Obras" },
  { href: "/admin/ingredientes", label: "Ingredientes" },
  { href: "/admin/pratos", label: "Pratos" },
  { href: "/admin/receitas", label: "Receitas" },
];

export function AdminNav() {
  const pathname = usePathname();
  return <AdminSections pathname={pathname} />;
}

export function AdminSections({ pathname = "" }: { pathname?: string }) {
  return (
    <nav aria-label="Administração" className="mb-6 flex flex-wrap gap-2">
      <ChipLink href="/admin" selected={pathname === "/admin"}>
        Início
      </ChipLink>
      {sections.map(({ href, label }) => (
        <ChipLink key={href} href={href} selected={pathname.startsWith(href)}>
          {label}
        </ChipLink>
      ))}
    </nav>
  );
}
