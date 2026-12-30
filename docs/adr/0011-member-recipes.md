# 0011: Receita de membro na mesma tabela, com revisão analisada

- **Status:** aceita
- **Data:** 2026-12-29

## Contexto

Até aqui, só o administrador escreve receitas, e o rascunho dele vai direto ao ar. Membros também vão escrever, e nada deles pode ser público sem aprovação, nem ao mudar uma receita publicada.

O modelo atual já separa o rascunho do que está no ar, mas não basta: a receita não tem autor, a revisão só pode ser `Draft`, a recusa é final e todo ingrediente precisa existir no catálogo.

## Decisão

- **Mesma tabela:** a receita de membro fica em `recipes`, com os mesmos estados e regras de conteúdo. A revisão continua sendo outra linha, no máximo uma por receita.
- **Origem e autor separados:** `origin` diz se a receita é do site ou de um membro, e nunca muda. `author_id` aponta para a conta e fica vazio quando ela é excluída. Assim, receita sem autor não vira receita do site.
- **Revisão analisada:** a revisão passa a aceitar `Draft`, `Pending` e `Rejected`. Um `CHECK` impede que ela seja publicada ou arquivada: aprovar copia o conteúdo para a receita original.
- **Só o autor muda o texto:** o administrador aprova, recusa ou arquiva. Não há disputa pela revisão única nem texto alheio com a assinatura do autor.
- **Assinatura no conteúdo:** o nome público fica na receita, é aprovado com ela e não vem do Google.
- **Ingrediente pelo nome:** uma linha pode guardar um nome digitado no lugar do ingrediente. O Domain recusa a aprovação enquanto houver nome não ligado ao catálogo.
- **Histórico em tabela própria:** cada envio e decisão é uma linha, que depois só muda para perder a ligação com uma conta excluída ou um rascunho descartado. Ela aponta para a receita original, porque a revisão é apagada na aprovação. O limite diário é contado nela, então o registro do envio continua existindo se o rascunho for descartado.

## Consequências

- Busca, página do prato e receita pública continuam filtrando só por `Published`.
- O mesmo formulário e a mesma prévia servem ao membro e ao administrador.
- Custo aceito: toda consulta da administração precisa separar pela origem. Esquecer isso mostraria rascunho de membro, e por isso cada rota tem teste.
- Custo aceito: `ingredient_id` deixa de ser obrigatório. Um `CHECK` exige o ingrediente ou o nome, mas "receita publicada só tem ingrediente ligado" envolve duas tabelas e fica garantido só pelo Domain.
- Custo aceito: um erro de digitação em receita de membro só é corrigido pelo autor, com nova análise.
- Excluir uma conta deixa de ser um único `DELETE`: apaga o que não foi publicado e tira a autoria do resto, na mesma transação.
- As receitas que já existem recebem a origem "site" na migration.

## Alternativas

- **Tabela separada para envios:** isolaria melhor o que não foi aprovado, mas duplicaria ingredientes, passos, validação e telas, e exigiria converter um modelo no outro.
- **Só `author_id`, sem origem:** teria uma coluna a menos, mas excluir a conta entregaria a receita à edição do administrador, e não daria para dizer que o autor foi removido.
- **Administrador corrige o texto:** agilizaria erros pequenos, mas publicaria com a assinatura do autor algo que ele não escreveu.
- **Nome do Google como autor:** dispensaria o campo, mas exporia o nome real e mudaria no login, sem aprovação.
- **Só ingredientes do catálogo:** manteria a coluna obrigatória, mas impediria o envio sempre que faltasse um ingrediente.
- **Guardar cada versão publicada:** permitiria comparar e voltar atrás. Não é necessário para aprovar, e pode ser acrescentado depois.
