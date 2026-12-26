# 0001: Monorepo

- **Status:** aceita
- **Data:** 2026-12-26

## Contexto

O projeto tem uma API e um site que mudam juntos e são mantidos por uma pessoa. Uma mudança no contrato da API costuma exigir ajuste no site.

## Decisão

API, site, testes, documentação e infraestrutura local ficam no mesmo repositório.

## Consequências

- Um pull request pode mudar a API e o site de uma vez, e o CI testa os dois juntos.
- Um clone basta para subir o ambiente completo.
- O CI roda os checks dos dois lados mesmo quando só um muda. Se isso pesar, filtramos por caminho.
- As versões de .NET e Node.js são fixadas no repositório, cada uma no seu arquivo.

## Alternativas

- **Um repositório por parte:** daria ciclos de entrega independentes, mas exigiria coordenar versões e pull requests em dois lugares.
