---
name: new-feature
description: Implementa uma funcionalidade do Cozinema no padrão do projeto, da especificação aos testes. Use quando pedirem para criar ou construir uma funcionalidade, um caso de uso, um endpoint ou uma tela.
---

# Nova funcionalidade

1. **Especificação.** Procure `docs/specs/<nome>.md`. Se não existir, faça perguntas e escreva o arquivo antes do código, com o que a funcionalidade faz, quem pode usar, como falha, limites, testes previstos e o que não entra. Espere a aprovação.
2. **Branch.** Parta da `main` atualizada.
3. **Domain.** Escreva a regra e o teste de unidade juntos. Crie `tests/Domain.Tests` se for a primeira regra.
4. **Application.** Cada caso de uso ganha uma pasta com handler, validação e DTOs.
5. **Infrastructure.** Acrescente a persistência e a migration, se houver.
6. **Api.** Crie um endpoint fino, com login por padrão. Teste sucesso, erros e cada nível de acesso. Atualize o contrato com `./scripts/generate-api.sh`.
7. **Site.** Crie a tela com carregamento, vazio e erro. Confira teclado e celular.
8. **Documentação.** Atualize `docs/ARCHITECTURE.md` se a estrutura mudou. Decisão importante vira um ADR.
9. **Prova.** Rode `./scripts/check.sh`, mostre a saída e abra o app para conferir.

Pule as camadas que a funcionalidade não usa. Projeto de teste novo entra em `Cozinema.slnx` e em `scripts/check.sh`.
