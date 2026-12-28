# 0008: Site consulta a API a cada pedido

- **Status:** aceita. O [ADR 0009](0009-browser-api-access.md) muda o acesso do navegador à API
- **Data:** 2026-12-26

## Contexto

O Next.js pode gerar as páginas no build, guardá-las por um tempo ou montá-las a cada pedido. O build da imagem do site não tem acesso à API, e uma receita tirada do ar precisa sumir logo.

O projeto usa `cacheComponents`. Nesse modo, o servidor envia primeiro a estrutura fixa da página e depois o conteúdo. O status HTTP sai junto com a estrutura, antes de a API responder.

## Decisão

- O servidor do site consulta a API a cada pedido e não guarda a resposta. O navegador não chama a API.
- A estrutura da página é gerada no build. O conteúdo entra por `Suspense`, com um estado de carregamento.
- `cacheComponents` continua ligado. Página que não existe responde 200, com a mensagem "Não encontrado" e `noindex`.

## Consequências

- O que deixa de ser público some do site no pedido seguinte.
- A imagem do site é gerada sem API nem banco.
- Cada visita gera ao menos uma consulta à API. Se o volume crescer, `use cache` com prazo curto pode ser adotado por página.
- Ferramentas de SEO podem apontar "soft 404". O `noindex` mantém essas páginas fora dos buscadores.
- Com a API fora do ar, a página de aviso também responde 200. Monitoramento do site não pode se basear só no status das páginas.
- O modo cozinhar roda no navegador depois de carregado e não depende de novas consultas.

## Alternativas

- **Guardar a resposta por alguns minutos:** reduziria as consultas, mas manteria no ar uma receita já retirada.
- **Desligar `cacheComponents`:** devolveria 404 de verdade, com o modelo anterior do Next.js. O atual será o padrão na próxima versão principal, e a migração ficaria para depois.
- **Conferir no Proxy se a página existe:** devolveria 404 de verdade, ao custo de mais uma consulta à API em cada visita.
