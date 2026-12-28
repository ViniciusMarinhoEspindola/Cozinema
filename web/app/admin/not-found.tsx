import type { Metadata } from "next";
import { ButtonLink } from "@/components/ui/button";
import { Panel } from "@/components/ui/panel";

export const metadata: Metadata = { title: "Não encontrado" };

/** Inside the layout of the administration, which already has the header. */
export default function NotFound() {
  return (
    <Panel>
      <h1 className="text-3xl">Não encontrado</h1>
      <p>Este item não existe ou foi apagado.</p>
      <ButtonLink href="/admin">Ir para a administração</ButtonLink>
    </Panel>
  );
}
