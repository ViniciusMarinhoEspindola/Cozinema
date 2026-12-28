# 0009: Navegador acessa a API pelo domínio do site

- **Status:** aceita, ainda não implementada
- **Data:** 2026-12-27

## Contexto

Pelo [ADR 0008](0008-web-rendering.md), só o servidor do site consulta a API. O login e os formulários mudam isso: o navegador precisa receber o cookie de sessão e enviar dados. Cookie enviado de forma automática abre espaço para CSRF, em que outro site dispara uma escrita em nome da pessoa.

## Decisão

- O site repassa `/api/*` para a API. Para o navegador, existe um só domínio, e a API não libera CORS.
- O repasse fica no `proxy.ts`, que lê `API_URL` ao rodar. O `rewrites` do `next.config.ts` fixaria o endereço no build da imagem.
- O navegador usa esse caminho para login, conta e escrita. A leitura das páginas continua no servidor do site, que repassa o cookie só nas páginas que exigem login.
- Toda requisição que não seja `GET`, `HEAD` ou `OPTIONS` precisa ter `Origin` igual ao endereço público do site. Sem `Origin`, ou com outro, a API responde 403. Isso soma ao `SameSite=Lax` e vale para todas as rotas, sem marcação em cada uma.
- `GET` nunca altera dados do catálogo nem da conta. O login é a exceção, protegido por `state`, `nonce` e PKCE.
- O endereço público vem de configuração. A API não o deduz dos cabeçalhos da requisição, nem no endereço de retorno do Google.

## Consequências

- Não há token de CSRF para buscar, guardar e renovar.
- Ferramenta de linha de comando precisa enviar `Origin` para escrever.
- Um XSS no próprio site passaria por essa defesa. Contra ele valem o escape do React, o lint e a CSP.
- O Next.js guarda o corpo na memória e, acima do limite dele, repassa só uma parte, sem erro. O limite da API precisa continuar menor que o do site, que é de 10 MB por padrão.
- A API vê o endereço do site como origem da conexão. Um limite por IP vai exigir confiar no cabeçalho do proxy de forma explícita.

## Alternativas

- **Server Actions:** já conferem a origem, mas cada gravação teria uma função no site só para repassar dados, e os erros da API seriam traduzidos duas vezes.
- **API em outro domínio:** exigiria CORS com credenciais e um cookie menos restrito.
- **Token de CSRF:** é a defesa clássica e funciona sem `Origin`, que todo navegador atual envia nas escritas. Acrescentaria uma consulta e um estado a cada formulário.
