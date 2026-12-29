# Arquitetura

Este documento descreve como o sistema é organizado hoje e as convenções que o código novo deve seguir. Os motivos de cada escolha estão em [adr/](adr/).

## Visão geral

```mermaid
flowchart LR
    navegador[Navegador] --> site[Site<br/>Next.js]
    site -->|lê| api
    navegador -->|/api, pelo endereço do site| site
    api -->|login| google[Google]
    api[API<br/>ASP.NET Core] -->|lê e grava dados| banco[(PostgreSQL)]
    migrate[migrate<br/>mesma imagem da API] -->|altera o esquema| banco
```

| Parte | Pasta | Responsabilidade |
| --- | --- | --- |
| Site | `web/` | Páginas e interação. Não acessa o banco nem contém regra de negócio |
| API | `src/` | Regras, permissões e acesso aos dados |
| Banco | `docker-compose.yml` | Dados |

O servidor do site consulta a API a cada pedido, no endereço da variável `API_URL`. O endereço público do site vem de `SITE_URL`, lida ao rodar, não no build. As páginas são montadas no servidor, conforme o [ADR 0008](adr/0008-web-rendering.md). Login e escrita saem do navegador para `/api`, no endereço do site, e uma rota em `web/app/api/` repassa para a API, conforme o [ADR 0009](adr/0009-browser-api-access.md).

## Organização do site

| Pasta em `web/` | O que contém |
| --- | --- |
| `app/` | Rotas. Cada página consulta a API e monta as funcionalidades |
| `features/` | Uma pasta por funcionalidade. As outras só importam o seu `index.ts` |
| `components/` | Marca e componentes comuns, sem conhecer pratos ou receitas |
| `lib/api/` | Cliente e tipos da API |
| `e2e/` | Testes no navegador |

A descrição das páginas está na [especificação do site](specs/public-site.md) e na da [administração](specs/catalog-admin.md#no-site).

## Camadas da API

```mermaid
flowchart TD
    Api --> Infrastructure
    Api --> Application
    Infrastructure --> Application
    Application --> Domain
```

| Projeto | O que contém | O que não pode conter |
| --- | --- | --- |
| `Cozinema.Domain` | Entidades e regras de negócio | Banco, HTTP ou outra camada |
| `Cozinema.Application` | Casos de uso, com suas permissões e validações | Infrastructure ou Api |
| `Cozinema.Infrastructure` | Banco e serviços externos | Api |
| `Cozinema.Api` | Endpoints, autenticação e composição | Regra de negócio |

[`tests/Architecture.Tests`](../tests/Architecture.Tests) cobra essas regras no CI.

## Contas e permissões

O login usa a conta Google, e a sessão fica em um cookie que só guarda o id da conta. O papel é lido no banco a cada requisição que exige login. As regras estão na [especificação de contas](specs/accounts.md) e no [ADR 0010](adr/0010-roles-and-sessions.md).

| A rota declara | Quem passa |
| --- | --- |
| Nada | Qualquer conta |
| `AllowAnonymous` | Qualquer pessoa |
| `RequireCapability` | Contas cujo papel tem aquela permissão, segundo `RoleCapabilities` |

| Configuração da API | Para que serve |
| --- | --- |
| `Site:Url` | Endereço público do site. Obrigatória |
| `Authentication:Google:ClientId` e `ClientSecret` | Credenciais do Google. Sem as duas, o login fica indisponível e o resto funciona |
| `Administration:FirstAdministratorEmail` | Conta promovida no login enquanto não há administrador |

## Saúde do serviço

| Rota | Significado | Banco fora do ar |
| --- | --- | --- |
| `/health/live` | O processo responde | 200 |
| `/health/ready` | A API consegue atender | 503, em cerca de 3 segundos no máximo |

A resposta nunca diz qual dependência falhou. O detalhe vai para o log.

## Convenções de API

- **Rotas:** prefixo `/api/v1`. A saúde do serviço fica fora dele.
- **Acesso:** login exigido por padrão, com 401 sem sessão. Cada rota pública é liberada de forma explícita, e um teste compara o acesso de cada rota com a lista esperada.
- **Escrita:** só é aceita com `Origin` igual ao endereço do site. Caso contrário, 403. Cada conta tem um limite de escritas por minuto, e o corpo tem tamanho máximo, conforme a [especificação](specs/accounts.md#limites).
- **Erros:** `ProblemDetails` com `code` estável e `traceId`, sem mensagem de exceção nem dado interno.
- **Entrada e saída:** um DTO por operação. Entidades não saem da API nem entram nela.
- **Listas:** sempre paginadas, com limite de 50 itens por página.
- **Cache:** leitura pública tem `ETag`, e o cliente confere antes de reusar. Todo o resto usa `no-store`.
- **Edição simultânea:** a versão da linha, que é o `xmin` do PostgreSQL, é conferida, e o conflito devolve 409. Regra que depende de mais de uma linha trava antes a linha da obra ou do prato.
- **Dado de outra pessoa:** a resposta é 404, como se ele não existisse.

## Leitura e busca

| Rota | Devolve |
| --- | --- |
| `/api/v1/titles/{slug}` | Obra e seus pratos |
| `/api/v1/dishes/{slug}` | Prato, cenas e resumo das receitas |
| `/api/v1/recipes/{id}` | Receita completa |
| `/api/v1/search` | Pratos que atendem à busca, com paginação |

O endpoint chama o caso de uso da Application, que lê por uma interface implementada na Infrastructure, conforme o [ADR 0006](adr/0006-data-access.md). Só o que é público é devolvido. As regras estão nas especificações do [catálogo](specs/catalog.md) e da [busca](specs/search.md).

## Contrato da API

O código da API é a fonte. Dele sai um documento OpenAPI, e do documento saem os tipos TypeScript do site:

```mermaid
flowchart LR
    codigo[Endpoints e DTOs] --> doc[web/lib/api/openapi.json] --> tipos[web/lib/api/schema.d.ts]
```

Os dois arquivos ficam no Git, e ninguém os edita à mão. Quem muda um endpoint ou DTO roda `./scripts/generate-api.sh` e inclui o resultado no mesmo commit. O CI recusa arquivo desatualizado: o job da API confere o documento, e o do site confere os tipos.

A API só publica o documento em desenvolvimento, em `/openapi/v1.json`.

## Banco

O comando `migrate` atualiza o esquema e termina antes de a API subir. No ambiente local, o `seed` vem em seguida e adiciona os pratos de desenvolvimento. A API usa outro usuário, que não altera tabelas e tem cada consulta limitada a 5 segundos. Os motivos estão no [ADR 0007](adr/0007-migrations-and-database-roles.md), e o modelo, na [especificação do catálogo](specs/catalog.md).

## Convenções de dados

- Toda mudança de esquema é uma migration versionada.
- Nomes no banco usam snake_case. Restrições começam com `ck_`, `fk_`, `ix_`, `pk_` ou `ak_`.
- O banco também protege a integridade, com chaves, índices únicos e restrições.
- Consultas são parametrizadas. SQL nunca é montado com texto recebido.
- Leituras projetam só os campos necessários.
- Testes de integração usam PostgreSQL real.

## Segurança

A coluna "Situação" separa o que já é verificado do que passa a valer quando a parte correspondente for criada.

| Risco (OWASP Top 10:2025) | Controle | Situação |
| --- | --- | --- |
| A01 Controle de acesso | Login por padrão, com o acesso de cada rota testado. O que não é público devolve 404 | Em vigor |
| A01 Controle de acesso | O dado pessoal é buscado pelo id da sessão, nunca por um id recebido | Em vigor |
| A01 Controle de acesso | Só administrador muda o catálogo. Visitante e membro são recusados em cada rota da API e em cada tela de `/admin` | Em vigor |
| A02 Configuração insegura | Contêineres sem root e portas locais só em `127.0.0.1` | Em vigor |
| A02 Configuração insegura | A API usa um usuário do banco sem permissão de alterar o esquema e não recebe a credencial do dono | Em vigor |
| A02 Configuração insegura | CSP, HSTS e CORS restrito | Antes da publicação |
| A03 Cadeia de suprimentos | Versões travadas, Actions fixadas por hash, imagens por digest, auditoria de pacotes e Dependabot | Em vigor |
| A04 Falhas criptográficas | Chaves de sessão guardadas no banco, fora do contêiner | Em vigor |
| A04 Falhas criptográficas | HTTPS e chaves de sessão cifradas | Antes da publicação |
| A05 Injeção | Lint recusa `dangerouslySetInnerHTML` | Em vigor |
| A05 Injeção | Consultas parametrizadas e teste com entrada maliciosa | Em vigor |
| A06 Desenho inseguro | Limite de tamanho e de frequência na escrita | Em vigor |
| A06 Desenho inseguro | Receita só entra ou muda no site quando o rascunho é publicado, na versão que o administrador viu. Rascunho nunca sai pela API pública | Em vigor |
| A07 Autenticação | Fluxo do [ADR 0005](adr/0005-google-login.md), testado com um Google falso, e proteção contra CSRF do [ADR 0009](adr/0009-browser-api-access.md) | Em vigor |
| A08 Integridade | Mudanças na `main` só por pull request, com CI e CodeQL obrigatórios, inclusive para administrador | Em vigor |
| A09 Registro e alertas | Login, falha de login e permissão negada vão para o log, só com o id da conta | Em vigor |
| A09 Registro e alertas | Log sem dado pessoal nem segredo | Em vigor como regra de revisão |
| A10 Condições excepcionais | Tratamento central de erros, tempo limite e resposta segura com o banco fora do ar | Em vigor |

O `gitleaks` verifica segredos antes do commit e no histórico inteiro, no CI. O GitHub também recusa push com segredo de formato conhecido.

## Qualidade

`scripts/check.sh` roda os mesmos checks na máquina local e no CI. `scripts/smoke-test.sh` sobe o ambiente completo e prova que os dados sobrevivem à troca dos contêineres e que a API não sobe quando uma migration falha.

`scripts/browser-test.sh` também sobe o ambiente completo e usa o site em um navegador com tamanho de celular: busca, modo cozinhar, login, conta, administração, teclado, uso sem JavaScript e acessibilidade com o axe, nos dois temas. Som, vibração e tela acesa são conferidos à mão, em um [celular Android](../README.md#em-um-celular-android). O login usa um Google falso, em `web/e2e/fake-google/`, que a API só aceita em desenvolvimento.
