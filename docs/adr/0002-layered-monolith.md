# 0002: Monólito em camadas

- **Status:** aceita
- **Data:** 2026-12-26

## Contexto

O sistema tem um domínio só, uma pessoa na manutenção e nenhuma parte que precise escalar sozinha. Ainda assim, as regras de negócio precisam ser testadas sem banco nem HTTP.

## Decisão

A API é uma aplicação ASP.NET Core única, dividida em quatro projetos: Api, Infrastructure, Application e Domain. As dependências apontam para dentro, e testes de arquitetura cobram essa direção.

## Consequências

- Há um só deploy e uma só transação de banco, sem chamadas de rede entre partes do sistema.
- O Domain pode ser testado de forma isolada.
- O código se divide em mais projetos do que um CRUD simples pediria.
- O ArchUnitNET não analisa o código de topo do `Program.cs`. Por isso, esse arquivo só faz a composição da aplicação.

## Alternativas

- **Microsserviços:** acrescentariam rede, implantação e observabilidade distribuídas sem resolver um problema atual.
- **Projeto único:** é mais simples no início, mas a separação dependeria só de disciplina.
