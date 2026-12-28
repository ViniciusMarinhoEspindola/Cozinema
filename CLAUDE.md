# Cozinema

Site de receitas de comidas que aparecem em filmes, séries e animes.

- Arquitetura e segurança: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- Decisões: [docs/adr/](docs/adr/)
- Especificações: `docs/specs/`, uma por funcionalidade, criada antes do código
- Regras por pasta: `.claude/rules/`

## Preparação do clone

- Instale o [gitleaks](https://github.com/gitleaks/gitleaks#installing).
- Ative os hooks: `git config core.hooksPath .githooks`

## Comandos

No Windows, rode os scripts pelo Git Bash.

- Tudo antes do pull request: `./scripts/check.sh`
- Verificação rápida: `./scripts/check.sh --fast`. Aceita também `--api` ou `--web`
- Ambiente completo: `docker compose up --build --wait`
- Prova do ambiente completo: `./scripts/smoke-test.sh`
- Teste do site no navegador: `./scripts/browser-test.sh`. Antes, uma vez: `cd web && pnpm test:browser:install`
- Só o banco: `docker compose up -d db`
- API: `dotnet run --project src/Cozinema.Api`, com `ConnectionStrings:Database` em `dotnet user-secrets`
- Migrations: `dotnet run --project src/Cozinema.Api -- migrate`, com `ConnectionStrings:Migrations` também
- Pratos de desenvolvimento: `dotnet run --project src/Cozinema.Api -- seed`
- Papel de uma conta: `dotnet run --project src/Cozinema.Api -- set-role <e-mail> <Member|Administrator>`
- Contrato da API, depois de mudar endpoint ou DTO: `./scripts/generate-api.sh`
- Site: `cd web && pnpm dev`
- Um teste da API: `dotnet test --project tests/Api.IntegrationTests/Api.IntegrationTests.csproj --filter-method "*Nome*"`
- Um teste do site: `cd web && pnpm test nome`

## Decisões

- A dependência aponta para dentro. Domain não referencia nenhuma outra camada, nem banco ou HTTP.
- O site não tem regra de negócio nem acesso ao banco.
- Sem MediatR, AutoMapper ou repositório genérico.
- Endpoint novo exige login por padrão. Rota pública é exceção explícita e testada.
- Dependência nova: perguntar antes e explicar o motivo.
- Nunca inventar dado de filme, série ou anime. Sem fonte conferida, deixar vazio.

## Padrões

- Código e commits em inglês. Documentos e textos da interface em português.
- Nomes: `cozinema` no repositório, nas imagens Docker e no banco. `Cozinema` nos namespaces .NET.
- Regra de negócio e permissão sempre têm teste.
- Arquivos de texto usam LF. Scripts e hooks entram no Git como executáveis: `git update-index --chmod=+x <arquivo>`.

## Git

- Commits no padrão Conventional Commits.
- Branch curta e um pull request por tarefa, com "Rebase and merge".
- Nunca pular os hooks com `--no-verify`.
- Segredo nunca entra no Git. Segredo que vazou é trocado, não só apagado.

## Pronto significa

- `./scripts/check.sh` passou, e a saída foi mostrada.
- Permissões testadas para cada nível de acesso, se a mudança tem endpoint.
- Documentação atualizada, se a estrutura ou uma decisão mudou.
