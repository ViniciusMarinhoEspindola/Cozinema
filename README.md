# Cozinema

**O prato em cena.** Receitas dos pratos que você viu em filmes, séries e animes.

> Em desenvolvimento. Já dá para buscar um prato, escolher a receita, cozinhar com ela no celular e manter o catálogo pelo próprio site.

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

### Login

Sem configuração, tudo funciona menos o login. Para ativá-lo, crie no [Google Cloud](https://console.cloud.google.com/auth/clients) um cliente OAuth do tipo "Aplicativo da Web", com o URI de redirecionamento `http://localhost:3000/api/v1/auth/callback`. Depois, com a API na máquina:

```sh
dotnet user-secrets set "Authentication:Google:ClientId" "..." --project src/Cozinema.Api
dotnet user-secrets set "Authentication:Google:ClientSecret" "..." --project src/Cozinema.Api
dotnet user-secrets set "Administration:FirstAdministratorEmail" "..." --project src/Cozinema.Api
```

No Docker, use as variáveis `GOOGLE_CLIENT_ID`, `GOOGLE_CLIENT_SECRET` e `FIRST_ADMINISTRATOR_EMAIL` no `.env`.

O e-mail configurado vira administrador ao entrar, se ainda não houver nenhum. Depois, o papel de quem já entrou uma vez muda por comando:

```sh
dotnet run --project src/Cozinema.Api -- set-role ana@example.com Administrator
```

O administrador mantém o catálogo em http://localhost:3000/admin.

### Migrations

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
./scripts/browser-test.sh   # sobe o ambiente completo e testa o site no navegador
./scripts/generate-api.sh   # atualiza os tipos do site depois de mudar a API
```

No Windows, rode os scripts pelo Git Bash.

O teste no navegador precisa do Chromium do Playwright. Instale-o uma vez, com `cd web && pnpm test:browser:install`.

### Em um celular Android

Som, vibração e tela acesa só se confirmam em um aparelho de verdade. O navegador só libera a tela acesa em endereço seguro, e `localhost` conta como seguro. Por isso, o celular acessa o site pelo cabo:

1. No celular, ative as opções do desenvolvedor e a depuração USB. Conecte o cabo e aceite o computador.
2. No computador, instale o [adb](https://developer.android.com/tools/releases/platform-tools) e confira se o aparelho aparece em `adb devices`.
3. Com o ambiente rodando, use `adb reverse tcp:3000 tcp:3000`.
4. Abra http://localhost:3000 no Chrome do celular.

Para desfazer, use `adb reverse --remove tcp:3000`.

## Tecnologias

| Parte | Tecnologia |
| --- | --- |
| API | ASP.NET Core em .NET 10, com EF Core |
| Site | Next.js 16, React, TypeScript e Tailwind CSS |
| Banco | PostgreSQL 18 |
| Testes | xUnit, Testcontainers, ArchUnitNET, Vitest, Playwright e axe |
| Entrega | Docker e GitHub Actions |

## Documentação

- [Arquitetura e segurança](docs/ARCHITECTURE.md)
- [Decisões de arquitetura](docs/adr/)
