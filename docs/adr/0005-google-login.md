# 0005: Login com Google

- **Status:** aceita, ainda não implementada
- **Data:** 2026-12-26

## Contexto

Guardar senhas traz obrigações: hash, recuperação de conta, segundo fator e resposta a vazamentos. O projeto não ganha nada fazendo isso por conta própria.

## Decisão

O login usa a conta Google por OpenID Connect, com Authorization Code e PKCE. A API conduz o fluxo e mantém a sessão em um cookie `HttpOnly`, `Secure` e `SameSite=Lax`. O navegador nunca recebe o token do Google.

## Consequências

- O sistema não armazena senhas.
- Quem não tem conta Google não consegue entrar.
- Se o Google ficar fora do ar, ninguém faz um novo login. As páginas públicas continuam funcionando.
- Sessão em cookie exige proteção contra CSRF nas operações de escrita.

## Alternativas

- **Senha própria:** acrescentaria risco e trabalho sem benefício para quem usa.
- **Token guardado no navegador:** ficaria exposto em caso de XSS.
- **Serviço de identidade terceirizado:** aceitaria mais provedores, com custo e dependência extra.
