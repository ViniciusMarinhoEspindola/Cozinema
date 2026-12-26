import { Panel } from "./panel";

/** The API did not answer. Trying again reloads the page, so it works without JavaScript. */
export function Unavailable() {
  return (
    <Panel>
      <h2 className="text-2xl">Não foi possível carregar</h2>
      <p>O Cozinema não respondeu agora. Espere um pouco e tente de novo.</p>
      <a
        href=""
        className="inline-flex min-h-12 items-center rounded-control bg-red px-5 py-3 font-bold text-white"
      >
        Tentar de novo
      </a>
    </Panel>
  );
}
