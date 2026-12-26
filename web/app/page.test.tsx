import { renderToStaticMarkup } from "react-dom/server";
import { expect, test } from "vitest";
import HomePage from "./page";

test("home page shows the site name as its main heading", () => {
  const html = renderToStaticMarkup(<HomePage />);

  expect(html).toMatch(/<h1[^>]*>Cozinema<\/h1>/);
});
