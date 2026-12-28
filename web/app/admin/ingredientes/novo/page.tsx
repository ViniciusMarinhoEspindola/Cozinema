import type { Metadata } from "next";
import {
  AdminContent,
  AdminProblem,
  IngredientForm,
  getAdminAccess,
} from "@/features/admin";

export const metadata: Metadata = { title: "Novo ingrediente" };

export default function Page() {
  return (
    <AdminContent>
      <Content />
    </AdminContent>
  );
}

async function Content() {
  const access = await getAdminAccess();
  if (access.status !== "ok")
    return (
      <AdminProblem status={access.status} path="/admin/ingredientes/novo" />
    );
  return (
    <>
      <h1 className="mb-5 text-4xl">Novo ingrediente</h1>
      <IngredientForm />
    </>
  );
}
