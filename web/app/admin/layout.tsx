import type { Metadata } from "next";
import { Suspense } from "react";
import { SiteHeader } from "@/components/brand/site-header";
import { AdminNav, AdminSections, UnsavedChanges } from "@/features/admin";

export const metadata: Metadata = {
  title: {
    default: "Administração",
    template: "%s | Administração | Cozinema",
  },
  robots: { index: false },
};

export default function AdminLayout({ children }: LayoutProps<"/admin">) {
  return (
    <>
      <SiteHeader />
      <main className="mx-auto max-w-3xl px-4 py-6">
        <Suspense fallback={<AdminSections />}>
          <AdminNav />
        </Suspense>
        <noscript>
          <p className="mb-6">Para mudar o catálogo, ative o JavaScript.</p>
        </noscript>
        <UnsavedChanges>{children}</UnsavedChanges>
      </main>
    </>
  );
}
