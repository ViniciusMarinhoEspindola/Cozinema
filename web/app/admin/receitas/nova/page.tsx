import type { Metadata } from "next";
import {
  AdminContent,
  AdminProblem,
  getAdminAccess,
  RecipeForm,
} from "@/features/admin";

export const metadata: Metadata = { title: "Nova receita" };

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
    return <AdminProblem status={access.status} path="/admin/receitas/nova" />;
  return (
    <>
      <h1 className="mb-2 text-4xl">Nova receita</h1>
      <p className="mb-5 text-muted">
        Ela começa como rascunho e só vai para o site quando for publicada. Pode
        ser salva sem ingredientes ou passos.
      </p>
      <RecipeForm />
    </>
  );
}
