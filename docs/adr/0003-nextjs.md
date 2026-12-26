# 0003: Next.js no site

- **Status:** aceita
- **Data:** 2026-12-26

## Contexto

As páginas públicas precisam ser encontradas em buscadores e abrir rápido no celular. Algumas telas também precisam de interação no navegador.

## Decisão

O site usa Next.js 16 com App Router, React e TypeScript. As páginas são geradas no servidor, e o código de cliente fica só onde há interação. O site não acessa o banco nem contém regra de negócio: tudo passa pela API.

## Consequências

- O HTML chega pronto, o que ajuda buscadores e aparelhos lentos.
- Há dois ambientes de execução para manter, .NET e Node.js.
- O framework muda rápido. A versão fica fixada, e as principais são atualizadas à mão.

## Alternativas

- **SPA em React:** exigiria outra solução para gerar as páginas no servidor.
- **Razor Pages ou Blazor:** manteria tudo em .NET, mas com menos opções para as telas interativas no celular.
