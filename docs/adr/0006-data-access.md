# 0006: Acesso a dados por interfaces de cada funcionalidade

- **Status:** aceita, ainda não implementada
- **Data:** 2026-12-26

## Contexto

Os casos de uso ficam na Application, que não pode referenciar a Infrastructure. Eles precisam ler e gravar dados sem conhecer o EF Core nem as funções de busca do PostgreSQL. Um repositório genérico está fora de questão: esconde o custo das consultas e oferece operações que ninguém usa.

## Decisão

A Application declara uma interface pequena para cada funcionalidade, com o nome do que ela precisa. A Infrastructure implementa com EF Core e Npgsql.

- **Tamanho:** até cerca de 5 métodos e um assunto só. Passou disso, a interface é dividida.
- **Leitura:** devolve um DTO pronto, com projeção e `AsNoTracking`. Nunca `IQueryable` nem entidade.
- **Escrita:** um repositório específico por agregado, só com os métodos usados.
- **PostgreSQL:** `unaccent`, `pg_trgm` e qualquer outro recurso do banco ficam só na Infrastructure.
- **Testes:** as consultas são testadas com PostgreSQL real, não com mock.

## Consequências

- A Application não depende de pacote de banco, e um teste de arquitetura passa a cobrar isso.
- As regras de entrada, como a leitura do texto da busca, são testadas sem banco.
- Custo aceito: há um arquivo a mais por funcionalidade, e handlers de leitura simples quase só repassam a chamada.
- Custo aceito: para entender uma consulta, é preciso abrir duas camadas.

## Alternativas

- **EF Core na Application, por uma interface do `DbContext`:** teria menos arquivos, e o handler mostraria a consulta inteira. Foi descartada porque a Application passaria a depender do EF Core e, na busca, também do provedor do PostgreSQL.
- **Repositório genérico:** padronizaria o acesso, mas com operações desnecessárias e consultas difíceis de otimizar.
