/** What to say when the API refuses a write. The person can always try again. */
const messages = new Map([
  ["invalid_request", "Confira os campos indicados."],
  [
    "invalid_state",
    "Não dá para fazer isso agora. Confira os campos indicados.",
  ],
  [
    "edit_conflict",
    "Outra pessoa mudou este item depois que você o abriu. Nada foi salvo.",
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

export function describeRefusal(code: string): string {
  return messages.get(code) ?? FAILED;
}
