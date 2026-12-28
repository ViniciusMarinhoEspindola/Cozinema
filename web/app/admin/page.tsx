import Link from "next/link";
import { AdminContent, AdminProblem, getAdminAccess } from "@/features/admin";

const sections = [
  {
    href: "/admin/obras",
    title: "Obras",
    text: "Filmes, séries, animes e os seus episódios.",
  },
  {
    href: "/admin/ingredientes",
    title: "Ingredientes",
    text: "Nomes e alérgenos usados nas receitas.",
  },
  {
    href: "/admin/pratos",
    title: "Pratos",
    text: "Pratos, as cenas em que aparecem e o minuto de cada uma.",
  },
];

export default function AdminHome() {
  return (
    <AdminContent>
      <Home />
    </AdminContent>
  );
}

async function Home() {
  const access = await getAdminAccess();
  if (access.status !== "ok")
    return <AdminProblem status={access.status} path="/admin" />;
  return (
    <>
      <h1 className="mb-5 text-4xl">Administração</h1>
      <ul className="flex flex-col gap-3">
        {sections.map(({ href, title, text }) => (
          <li key={href}>
            <Link
              href={href}
              className="block rounded-card bg-surface px-5 py-4"
            >
              <span className="block font-bold underline underline-offset-4">
                {title}
              </span>
              <span className="text-muted">{text}</span>
            </Link>
          </li>
        ))}
      </ul>
    </>
  );
}
