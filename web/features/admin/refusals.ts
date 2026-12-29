/** What to say when the API refuses a write. The person can always try again. */
const messages = new Map([
  ["invalid_request", "Confira os campos indicados."],
  [
    "invalid_state",
    "Não dá para fazer isso agora. Confira os campos indicados.",
  ],
  [
    "edit_conflict",
    "Este item mudou depois que você o abriu. Nada foi salvo agora.",
  ],
  ["already_exists", "Já existe outro item igual."],
  ["in_use", "Não dá para apagar: este item está em uso."],
  ["not_found", "Este item não existe mais."],
  ["forbidden", "Sua conta não pode mais fazer isso."],
  ["payload_too_large", "O conteúdo é grande demais."],
  [
    "rate_limited",
    "Muitas mudanças seguidas. Espere um minuto e tente de novo.",
  ],
]);

export const FAILED = "O Cozinema não respondeu agora. Tente de novo.";

/** For a conflict after a save without an answer: the change may be the one of this person. */
export const MAYBE_SAVED =
  "Este item mudou, e pode ter sido pela sua tentativa anterior, que ficou sem resposta. Recarregue para conferir.";

export function describeRefusal(code: string): string {
  return messages.get(code) ?? FAILED;
}
