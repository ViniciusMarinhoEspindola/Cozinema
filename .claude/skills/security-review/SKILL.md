---
name: security-review
description: Revisa a segurança das mudanças da branch atual do Cozinema contra a tabela de controles de docs/ARCHITECTURE.md. Use antes de abrir um pull request ou quando pedirem uma revisão de segurança.
---

# Revisão de segurança

Só revise. Não corrija nada sem pedido.

1. Leia a seção "Segurança" de `docs/ARCHITECTURE.md`.
2. Liste as mudanças: `git diff main...HEAD`, mais o que ainda não foi commitado.
3. Para cada risco que as mudanças tocam, confirme o controle no código e o teste que o prova. Confira em especial:
   - Rota nova sem login ou liberada sem justificativa e teste.
   - Acesso a dado de outra pessoa. A resposta deve ser 404.
   - Entrada sem validação, sem limite de tamanho ou usada para montar SQL ou HTML.
   - Segredo, dado pessoal ou detalhe interno em código, log ou resposta de erro.
   - Dependência, Action ou imagem sem versão fixada.
   - Operação externa sem tempo limite ou que libera o acesso quando falha.
4. Se um controle passou a valer com esta mudança, a coluna "Situação" deve ser atualizada no mesmo pull request.

## Resultado

Liste só problemas reais, do mais grave ao menos grave. Para cada um, informe arquivo e linha, como explorar e como corrigir. Se não houver nenhum, diga isso e liste o que foi conferido.
