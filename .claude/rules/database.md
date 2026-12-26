---
paths:
  - "src/Cozinema.Infrastructure/**"
  - "docker-compose.yml"
  - "tests/Api.IntegrationTests/**"
---

# Banco de dados

- Nunca edite uma migration que já está na `main`. Crie outra.
- Regra de integridade também vira restrição no banco, não só validação no código.
- Leitura usa projeção para DTO e `AsNoTracking`.
- Sem SQL montado com texto recebido.
- Lista sempre com paginação e ordenação estável.
- Teste de integração usa PostgreSQL real, com Testcontainers.
- A imagem do PostgreSQL é a mesma em `docker-compose.yml` e `PostgresFixture.cs`. Atualize as duas juntas.
- No PostgreSQL 18, o volume fica em `/var/lib/postgresql`.
