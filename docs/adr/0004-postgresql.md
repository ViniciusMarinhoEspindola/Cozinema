# 0004: PostgreSQL

- **Status:** aceita
- **Data:** 2026-12-26

## Contexto

Os dados são relacionais e dependem de restrições de integridade. A busca por texto precisa tolerar falta de acento e erro de digitação.

## Decisão

O banco é o PostgreSQL 18. A busca usa os recursos do próprio banco, com as extensões `unaccent` e `pg_trgm`, sem um serviço de busca separado.

## Consequências

- Há um só serviço de dados para operar, copiar e restaurar.
- Os testes de integração usam um PostgreSQL real, porque um banco em memória não reproduz essas extensões.
- Se o volume crescer muito, um serviço de busca dedicado pode ser necessário.
- Desde a versão 18, a imagem Docker guarda os dados em `/var/lib/postgresql`. Trocar a versão principal exige migrar os dados.

## Alternativas

- **SQL Server:** integra bem com .NET, mas a licença pesa na hospedagem.
- **PostgreSQL com Elasticsearch:** daria uma busca mais rica, ao custo de mais um serviço e de sincronizar os dados.
