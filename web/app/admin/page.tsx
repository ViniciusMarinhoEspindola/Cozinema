import Link from "next/link";
import {
  AdminContent,
  AdminProblem,
  formatEdit,
  getAdminAccess,
  listHref,
} from "@/features/admin";
import { listOpenDrafts } from "@/lib/api/client";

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
  {
    href: "/admin/receitas",
    title: "Receitas",
    text: "Ingredientes e passos, com prévia antes de publicar.",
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
  const [access, drafts] = await Promise.all([
    getAdminAccess(),
    listOpenDrafts({ page: 1 }),
  ]);
  if (access.status !== "ok")
    return <AdminProblem status={access.status} path="/admin" />;
  return (
    <>
      <h1 className="mb-5 text-4xl">Administração</h1>
      <OpenDrafts drafts={drafts} />
      <h2 className="mb-3 text-2xl">Catálogo</h2>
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

/** So a change is not forgotten before it gets to the site. */
function OpenDrafts({
  drafts,
}: {
  drafts: Awaited<ReturnType<typeof listOpenDrafts>>;
}) {
  return (
    <section className="mb-8">
      <h2 className="mb-3 text-2xl">Rascunhos abertos</h2>
      {drafts.status !== "ok" ? (
        <p>Não foi possível carregar os rascunhos agora.</p>
      ) : drafts.data.total === 0 ? (
        <p className="text-muted">Nenhum rascunho aberto.</p>
      ) : (
        <>
          <ul className="divide-y divide-line">
            {drafts.data.items.map((recipe) => (
              <li key={recipe.id}>
                <Link
                  href={`/admin/receitas/${recipe.id}`}
                  className="flex min-h-14 flex-wrap items-center justify-between gap-x-4 py-2"
                >
                  <span className="font-bold break-words underline underline-offset-4">
                    {recipe.dishName}: {recipe.name}
                  </span>
                  {recipe.draftEditedAt && (
                    <span className="text-muted">
                      Editada em {formatEdit(recipe.draftEditedAt)}
                    </span>
                  )}
                </Link>
              </li>
            ))}
          </ul>
          {drafts.data.total > drafts.data.items.length && (
            <Link
              href={listHref("/admin/receitas", {
                q: "",
                page: 1,
                drafts: true,
              })}
              className="inline-flex min-h-11 items-center underline underline-offset-4"
            >
              Ver os {drafts.data.total} rascunhos
            </Link>
          )}
        </>
      )}
    </section>
  );
}
