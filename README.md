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

Para parar, use `docker compose down`. Os dados do banco são mantidos. Se uma porta estiver ocupada, copie `.env.example` para `.env` e troque o valor.

## Como desenvolver

Instale o SDK do .NET 10, o Node.js 26, o pnpm e o [gitleaks](https://github.com/gitleaks/gitleaks#installing). Depois, prepare o clone uma vez:

```sh
git config core.hooksPath .githooks
dotnet user-secrets set "ConnectionStrings:Database" "Host=localhost;Database=cozinema;Username=cozinema;Password=cozinema" --project src/Cozinema.Api
cd web && pnpm install
```

No dia a dia, suba só o banco e rode a API e o site na máquina, cada um em um terminal:

```sh
docker compose up -d db
dotnet run --project src/Cozinema.Api
cd web && pnpm dev
```

## Como verificar

```sh
./scripts/check.sh          # formatação, lint, tipos, build e testes
./scripts/check.sh --fast   # sem testes de integração nem build do site
./scripts/smoke-test.sh     # sobe o ambiente completo e testa
```

No Windows, rode os scripts pelo Git Bash.

## Tecnologias

| Parte | Tecnologia |
| --- | --- |
| API | ASP.NET Core em .NET 10 |
| Site | Next.js 16, React, TypeScript e Tailwind CSS |
| Banco | PostgreSQL 18 |
| Testes | xUnit, Testcontainers, ArchUnitNET e Vitest |
| Entrega | Docker e GitHub Actions |

## Documentação

- [Arquitetura e segurança](docs/ARCHITECTURE.md)
- [Decisões de arquitetura](docs/adr/)
