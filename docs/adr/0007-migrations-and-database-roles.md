# 0007: Migrations em serviço separado e usuário restrito para a API

- **Status:** aceita
- **Data:** 2026-12-26

## Contexto

O esquema do banco muda junto com o código, e um clone novo deve subir com um comando. Se a própria API aplicasse as migrations, ela precisaria de permissão para alterar tabelas, e uma falha de segurança nela alcançaria o esquema inteiro.

## Decisão

As migrations rodam em um serviço separado, com a mesma imagem da API, que termina antes de a API subir. O banco tem dois usuários:

| Usuário | Pode | Quem usa |
| --- | --- | --- |
| `cozinema` | Alterar o esquema, do qual é dono | Só `migrate` |
| `cozinema_api` | Ler e gravar dados | API e `seed` |

### Comandos

- **`migrate`** aplica as migrations, cria ou atualiza o `cozinema_api` e concede a ele `SELECT`, `INSERT`, `UPDATE` e `DELETE` nas tabelas do catálogo. O histórico de migrations fica de fora. Recusa um `cozinema_api` que seja administrador, dono de algum objeto ou membro de outro papel, porque revogar permissões não alcançaria esses casos. Pode rodar várias vezes.
- **`seed`** carrega os dados de desenvolvimento. É um passo à parte, descrito na [especificação do catálogo](../specs/catalog.md#carga-de-desenvolvimento).

Fora do Docker, `dotnet run --project src/Cozinema.Api -- migrate` faz o mesmo.

### Credenciais

| Contêiner | `ConnectionStrings:Migrations` | `ConnectionStrings:Database` |
| --- | --- | --- |
| `migrate` | Recebe | Recebe, para criar o usuário com esse nome e senha |
| `seed` | Não recebe | Recebe |
| `api` | Não recebe | Recebe |

### Ordem no Compose

`db`, `migrate`, `seed` e `api`, cada um esperando o anterior com `service_completed_successfully` (no banco, `service_healthy`). Se a migration falhar, a API não sobe e o erro fica no log do `migrate`.

### Tempo limite

O `cozinema_api` tem `statement_timeout` de 5 segundos, definido no próprio usuário pelo `migrate`. Vale para toda conexão, sem depender de configuração na API. A consulta interrompida vira 503. Um servidor que parou de responder não aplica o próprio limite, então a API também tem os seus: 5 segundos para conectar e 8 por consulta. O `cozinema` não tem esse limite, porque criar um índice pode demorar.

## Como provar

- Com o `cozinema_api`, `CREATE TABLE`, `ALTER TABLE` e `DROP TABLE` falham por permissão, e ler e gravar dados funciona.
- Com o `cozinema_api`, uma consulta de mais de 5 segundos é cancelada, e a API responde 503.
- As variáveis dos contêineres `api` e `seed` não contêm `ConnectionStrings:Migrations`.
- Uma migration quebrada de propósito impede a API de subir.

## Consequências

- Uma falha na API não permite alterar nem apagar tabelas. Os dados continuam ao alcance dela.
- O `statement_timeout` protege contra consulta pesada, não contra invasor: o próprio usuário pode mudá-lo na sessão.
- Usuários e suas configurações não fazem parte do `pg_dump` de um banco. Ao restaurar em outro servidor, crie o `cozinema_api` antes ou restaure com `--no-privileges`, e rode `migrate` depois.
- No Compose, `cozinema` também é superusuário, porque a imagem do PostgreSQL o cria assim. O projeto não depende disso: basta ser dono do banco e poder criar usuários.
- Na máquina de quem desenvolve, as duas conexões ficam no mesmo `dotnet user-secrets`, então a API iniciada fora do Docker consegue ler a de migrations. É aceito só no ambiente local.

## Alternativas

- **API aplica ao iniciar:** seria mais simples, mas exigiria permissão de esquema na API, e duas instâncias poderiam disputar a mesma migration.
- **Comando manual:** daria controle total, mas um clone novo deixaria de subir com um comando.
- **Script SQL na criação do volume:** a imagem só o executa em volume novo, então quem já tem o banco não receberia o usuário.
