---
paths:
  - "src/Cozinema.Infrastructure/**"
  - "docker-compose.yml"
  - "tests/Api.IntegrationTests/**"
---

# Banco de dados

- Nunca edite uma migration que já está na `main`. Crie outra. O comando está no `README.md`.
- Aplique com o comando `migrate`, não com `dotnet ef database update`: ele também dá acesso ao usuário da API.
- Consulta fica na Infrastructure, atrás de uma interface da funcionalidade: `docs/adr/0006-data-access.md`.
- Regra de integridade também vira restrição no banco, não só validação no código.
- Leitura usa projeção para DTO e `AsNoTracking`.
- Sem SQL montado com texto recebido.
- Lista sempre com paginação e ordenação estável.
- Teste de integração usa PostgreSQL real, com Testcontainers.
- A imagem do PostgreSQL é a mesma em `docker-compose.yml` e `PostgresFixture.cs`. Atualize as duas juntas.
- No PostgreSQL 18, o volume fica em `/var/lib/postgresql`.
