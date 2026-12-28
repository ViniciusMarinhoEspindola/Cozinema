import type { Metadata } from "next";
import {
  AdminContent,
  AdminProblem,
  TitleForm,
  getAdminAccess,
} from "@/features/admin";

export const metadata: Metadata = { title: "Nova obra" };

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
    return <AdminProblem status={access.status} path="/admin/obras/nova" />;
  return (
    <>
      <h1 className="mb-5 text-4xl">Nova obra</h1>
      <TitleForm />
    </>
  );
}
