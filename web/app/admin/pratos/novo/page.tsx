import type { Metadata } from "next";
import {
  AdminContent,
  AdminProblem,
  DishForm,
  getAdminAccess,
} from "@/features/admin";

export const metadata: Metadata = { title: "Novo prato" };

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
    return <AdminProblem status={access.status} path="/admin/pratos/novo" />;
  return (
    <>
      <h1 className="mb-5 text-4xl">Novo prato</h1>
      <DishForm />
    </>
  );
}
