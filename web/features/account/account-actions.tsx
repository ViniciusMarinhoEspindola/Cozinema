"use client";

import { useState } from "react";
import { Button, ButtonAnchor } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { send } from "@/lib/api/browser";

export function AccountActions() {
  const [confirming, setConfirming] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  async function leave(
    method: "POST" | "DELETE",
    path: string,
    message: string,
  ) {
    setConfirming(false);
    setBusy(true);
    setError("");
    if ((await send(method, path)) === "failed") {
      setBusy(false);
      setError(message);
      return;
    }
    // Loads everything again, so nothing of the account stays in the memory of the page.
    // eslint-disable-next-line @next/next/no-location-assign-relative-destination
    window.location.assign("/");
  }

  return (
    <div className="flex flex-col items-start gap-8">
      <Button
        disabled={busy}
        onClick={() =>
          leave(
            "POST",
            "/auth/logout",
            "Não foi possível sair agora. Tente de novo.",
          )
        }
      >
        Sair
      </Button>

      <section className="flex flex-col items-start gap-3">
        <h2 className="text-2xl">Seus dados</h2>
        <p>
          Baixe tudo o que o Cozinema guarda sobre você, em um arquivo JSON.
        </p>
        <ButtonAnchor variant="secondary" href="/api/v1/me/export" download>
          Baixar meus dados
        </ButtonAnchor>
      </section>

      <section className="flex flex-col items-start gap-3">
        <h2 className="text-2xl">Excluir a conta</h2>
        <p>Apaga a conta e os seus dados na hora. Não dá para desfazer.</p>
        <Button
          variant="secondary"
          disabled={busy}
          onClick={() => setConfirming(true)}
        >
          Excluir minha conta
        </Button>
      </section>

      <p role="alert" className="font-bold text-accent empty:hidden">
        {error}
      </p>

      <ConfirmDialog
        open={confirming}
        title="Excluir a conta?"
        confirmLabel="Excluir para sempre"
        cancelLabel="Manter a conta"
        onCancel={() => setConfirming(false)}
        onConfirm={() =>
          leave(
            "DELETE",
            "/me",
            "Não foi possível excluir a conta agora. Tente de novo.",
          )
        }
      >
        <p>
          Seus dados serão apagados agora, e você sairá do Cozinema em todos os
          aparelhos.
        </p>
      </ConfirmDialog>
    </div>
  );
}
