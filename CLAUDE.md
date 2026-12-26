# Cozinema

Site de receitas de comidas que aparecem em filmes, séries e animes.

## Preparação do clone

- Instale o [gitleaks](https://github.com/gitleaks/gitleaks#installing).
- Ative os hooks: `git config core.hooksPath .githooks`

## Decisões

- Monorepo: API em ASP.NET Core (.NET 10), site em Next.js 16 e banco PostgreSQL 18.
- A API é um monólito em camadas: Api, Infrastructure, Application e Domain.
- A dependência aponta para dentro. Domain não referencia nenhuma outra camada, nem banco ou HTTP.
- O site não tem regra de negócio nem acesso ao banco.
- Sem MediatR, AutoMapper ou repositório genérico.
- Dependência nova: perguntar antes e explicar o motivo.

## Padrões

- Código e commits em inglês. Documentos e textos da interface em português.
- Nomes: `cozinema` no repositório, nas imagens Docker e no banco. `Cozinema` nos namespaces .NET.
- C#: `Nullable` ligado e avisos tratados como erro.
- TypeScript: modo `strict`, sem `any`.
- Regra de negócio e permissão sempre têm teste.
- Arquivos de texto usam LF. Scripts e hooks entram no Git como executáveis: `git update-index --chmod=+x <arquivo>`.

## Git

- Commits no padrão Conventional Commits.
- Branch curta e um pull request por tarefa, com "Rebase and merge".
- Nunca pular os hooks com `--no-verify`.
- Segredo nunca entra no Git. Segredo que vazou é trocado, não só apagado.
