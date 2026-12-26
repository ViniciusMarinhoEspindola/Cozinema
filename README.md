# Cozinema

**O prato em cena.** Receitas dos pratos que você viu em filmes, séries e animes.

> Em desenvolvimento. Por enquanto, o repositório tem a base técnica: API, site, banco, testes e CI.

## Como rodar

Você só precisa do [Docker](https://docs.docker.com/get-started/get-docker/):

```sh
docker compose up --build --wait
```

- Site: http://localhost:3000
- API: http://localhost:5080/health/ready
- Um prato, em JSON: http://localhost:5080/api/v1/dishes/onigiri
- Uma busca, em JSON: http://localhost:5080/api/v1/search?q=lamen

Para parar, use `docker compose down`. Os dados do banco são mantidos. Se uma porta estiver ocupada, copie `.env.example` para `.env` e troque o valor.

## Como desenvolver

Instale o SDK do .NET 10, o Node.js 26, o pnpm e o [gitleaks](https://github.com/gitleaks/gitleaks#installing). Depois, prepare o clone uma vez:

```sh
git config core.hooksPath .githooks
dotnet user-secrets set "ConnectionStrings:Migrations" "Host=localhost;Database=cozinema;Username=cozinema;Password=cozinema" --project src/Cozinema.Api
dotnet user-secrets set "ConnectionStrings:Database" "Host=localhost;Database=cozinema;Username=cozinema_api;Password=cozinema_api" --project src/Cozinema.Api
cd web && pnpm install
```

São dois usuários do banco: `cozinema` altera o esquema, e `cozinema_api` só lê e grava dados. O [ADR 0007](docs/adr/0007-migrations-and-database-roles.md) explica o motivo.

No dia a dia, suba só o banco e aplique as migrations. O comando também cria o `cozinema_api`. O `seed` adiciona os pratos de desenvolvimento, sem mexer no que já existe. Os dois podem rodar quantas vezes for preciso:

```sh
docker compose up -d --wait db
dotnet run --project src/Cozinema.Api -- migrate
dotnet run --project src/Cozinema.Api -- seed
```

Depois, rode a API e o site na máquina, cada um em um terminal:

```sh
dotnet run --project src/Cozinema.Api
cd web && pnpm dev
```

O site procura a API em `http://localhost:5080`. Para usar outro endereço, defina `API_URL` em `web/.env.local`. O endereço público do site, usado em links compartilhados e no mapa do site, fica em `SITE_URL`.

Para criar uma migration depois de mudar o modelo:

```sh
dotnet tool restore
dotnet ef migrations add NomeDaMudanca --project src/Cozinema.Infrastructure --startup-project src/Cozinema.Infrastructure --output-dir Database/Migrations
```

## Como verificar

```sh
./scripts/check.sh          # formatação, lint, tipos, build e testes
./scripts/check.sh --fast   # sem testes de integração nem build do site
./scripts/smoke-test.sh     # sobe o ambiente completo e testa
./scripts/generate-api.sh   # atualiza os tipos do site depois de mudar a API
```

No Windows, rode os scripts pelo Git Bash.

## Tecnologias

| Parte | Tecnologia |
| --- | --- |
| API | ASP.NET Core em .NET 10, com EF Core |
| Site | Next.js 16, React, TypeScript e Tailwind CSS |
| Banco | PostgreSQL 18 |
| Testes | xUnit, Testcontainers, ArchUnitNET e Vitest |
| Entrega | Docker e GitHub Actions |

## Documentação

- [Arquitetura e segurança](docs/ARCHITECTURE.md)
- [Decisões de arquitetura](docs/adr/)
