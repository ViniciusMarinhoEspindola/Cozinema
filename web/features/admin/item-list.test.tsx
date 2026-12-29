import { renderToStaticMarkup } from "react-dom/server";
import { expect, test } from "vitest";
import { ItemList, listHref, parseListAddress } from "./item-list";

test("the address keeps the search and the page, and ignores what is invalid", () => {
  expect(parseListAddress({ q: " pão ", pagina: "2" })).toEqual({
    q: "pão",
    page: 2,
  });
  expect(parseListAddress({ pagina: "-1" })).toEqual({ q: "", page: 1 });
  expect(parseListAddress({ q: "a".repeat(200) }).q).toHaveLength(100);
  expect(listHref("/admin/obras", { q: "a b", page: 2 })).toBe(
    "/admin/obras?q=a+b&pagina=2",
  );
  expect(listHref("/admin/receitas", { q: "", page: 2, drafts: true })).toBe(
    "/admin/receitas?rascunho=sim&pagina=2",
  );
  expect(listHref("/admin/obras", { q: "", page: 1 })).toBe("/admin/obras");
});

test("shows each item with its link, or says that there is none", () => {
  const render = (items: { id: string; name: string }[]) =>
    renderToStaticMarkup(
      <ItemList
        title="Obras"
        path="/admin/obras"
        newItem={{ href: "/admin/obras/nova", label: "Nova obra" }}
        address={{ q: "x", page: 1 }}
        list={{ items, page: 1, pageSize: 20, total: items.length }}
        describe={() => "Filme"}
      />,
    );

  expect(render([{ id: "1", name: "Aurora" }])).toContain(
    'href="/admin/obras/1"',
  );
  expect(render([])).toContain("Nada encontrado");
});
