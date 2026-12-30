# Envio e análise de receitas

- **Status:** aceita
- **Relacionadas:** [catálogo](catalog.md), [administração](catalog-admin.md), [contas](accounts.md), [ADR 0011](../adr/0011-member-recipes.md)

## O que faz

Permite que um membro escreva uma receita para um prato do site e a envie para análise. **Nada escrito por um membro aparece no site sem aprovação, inclusive mudanças em uma receita já publicada.**

## Quem pode usar

| Quem | Pode |
| --- | --- |
| Visitante | Ler as receitas publicadas |
| Qualquer conta | Escrever, enviar, corrigir e arquivar as próprias receitas |
| `Administrator` | O mesmo, e analisar o que foi enviado, inclusive por ele |

- Receita de outra pessoa devolve 404 nas rotas do autor, como se não existisse.
- As rotas de análise exigem uma permissão própria. Visitante recebe 401 e membro recebe 403, exista ou não a receita.
- O administrador só vê o texto de um membro depois do envio. Quem analisa vê a assinatura, nunca o nome do Google nem o e-mail.

## Origem da receita

| Origem | Quem muda o texto | Como vai ao ar |
| --- | --- | --- |
| Site | Administrador, na [administração](catalog-admin.md#receita) | Publicação direta |
| Membro | Só o autor | Aprovação |
| Membro com conta excluída | Ninguém. O administrador ainda pode arquivá-la | Não muda mais |

As receitas que já existem são do site. A receita que um administrador escreve pela própria conta é de membro e passa pela análise.

## Estados

```mermaid
stateDiagram-v2
    state "Rascunho" as rascunho
    state "Em análise" as analise
    state "Recusada" as recusada
    state "No ar" as ar
    state "Arquivada" as arquivada
    [*] --> rascunho: criar
    rascunho --> analise: enviar
    analise --> rascunho: retirar
    analise --> ar: aprovar
    analise --> recusada: recusar
    recusada --> rascunho: salvar correção
    ar --> arquivada: arquivar
```

- **Em análise**, o texto não muda. Para mexer nele, o autor retira o envio.
- **Recusada** traz o motivo. Salvar uma correção a devolve a rascunho, e ela pode ser enviada de novo.
- **Descartar** apaga um rascunho ou uma recusada, com confirmação.

### Mudar uma receita no ar

- Editar cria uma revisão com cópia do texto, no máximo uma por receita. Ela passa pelos mesmos estados: rascunho, em análise e recusada.
- A versão no ar não muda até a aprovação. Recusar, retirar ou descartar a revisão não a afeta.
- Aprovar troca o conteúdo de uma vez e apaga a revisão. O id e o endereço não mudam.

### Arquivar

- Tira a receita do ar, com confirmação, e é definitivo.
- **Pelo autor:** com revisão aberta, a resposta é 409. Ele a descarta antes.
- **Pelo administrador:** exige um motivo, que o autor vê. Funciona mesmo com revisão aberta, que é apagada. Assim, ninguém impede a retirada mantendo uma revisão.
- Se for a única receita publicada do prato, ele deixa de ser [visível](catalog.md#leitura). A confirmação avisa o administrador.

## Escrever

- O membro parte da página de um prato. Só prato visível recebe receita, e o prato não muda depois.
- Prato que não existe e prato que não é visível dão o mesmo erro, para não revelar o que está em preparação.
- Os campos e limites são os do [catálogo](catalog.md#modelo), mais a assinatura. O rascunho pode ser salvo sem ingredientes ou passos.

### Assinatura

- É como o autor quer aparecer: opcional, em uma linha, com até 60 caracteres. O formulário avisa que ela é pública e não sugere o nome do Google.
- Faz parte do conteúdo. É analisada com a receita, e mudá-la ou tirá-la exige nova análise.

| Situação | O que a página da receita diz |
| --- | --- |
| Receita do site | Nada |
| Com assinatura | "Enviada por …" |
| Sem assinatura | "Enviada por um membro" |
| Conta excluída | "Enviada por um autor removido" |

### Ingrediente que não está no catálogo

- O autor procura no catálogo e, se não achar, digita o nome, com até 200 caracteres. Cada linha tem um ingrediente do catálogo ou um nome digitado.
- A busca devolve só id e nome, para qualquer conta.
- Com nome digitado, a prévia mostra os alérgenos como incompletos.
- Na análise, o administrador liga o nome a um ingrediente. Se ele não existe, cadastra antes, com os alérgenos, na tela de ingredientes. A ligação pode ser trocada até a decisão.
- **Receita com nome ainda não ligado não pode ser aprovada.**

## Enviar

- É feito a partir da prévia e leva a versão mostrada nela. Se o rascunho mudou, a resposta é 409.
- Exige ao menos um ingrediente, um passo e a declaração de que o texto é próprio.
- Antes do envio, a página avisa que a receita publicada continua no site, sem autor, se a conta for excluída.

## Analisar

- A fila mostra os envios, do mais antigo para o mais novo, e diz se é receita nova ou mudança.
- A análise mostra a receita como o público a verá, com alérgenos e aviso de álcool. Em uma mudança, mostra também a versão no ar.
- O administrador não muda o texto. A única coisa que ele altera é a ligação de ingredientes.
- **Aprovar** leva a versão que foi vista. Se o autor retirou o envio ou algo mudou, a resposta é 409.
- **Carne, ovo ou conserva:** para aprovar, é preciso responder se a receita leva algum deles. Se levar, é preciso confirmar que o cozimento e o armazenamento estão descritos. Sem isso, a API recusa a aprovação.
- **Recusar** exige um motivo, com até 1.000 caracteres.

## Histórico

Cada envio, retirada, aprovação, recusa e arquivamento é registrado com data, conta, motivo e, na aprovação, a resposta sobre carne, ovo ou conserva. O registro do envio guarda também a declaração de texto próprio.

- O autor vê o que aconteceu, quando e por quê, mas não quem decidiu.
- O administrador vê o mesmo durante a análise.
- O histórico não é público e não guarda o texto de cada versão.

## Conta

- **Exportação:** traz as receitas do autor em qualquer estado, com assinatura e histórico, e as decisões que a pessoa tomou como administradora.
- **Exclusão:** apaga rascunhos, envios, recusadas e revisões. O que está no ar ou arquivado fica, sem assinatura e sem ligação com a conta. O histórico dessas receitas também fica, sem dizer quem agiu.

## Rotas

Todas em `/api/v1`. O id é sempre o da receita, nunca o da revisão. As versões seguem as [regras da administração](catalog-admin.md#regras-comuns) e vão em `?version=`.

| Rota | O que faz | Acesso |
| --- | --- | --- |
| `GET /ingredients` | Procura ingredientes por parte do nome, em `q` | Com login |
| `GET /me/recipes` | Lista as próprias receitas e suas situações | Com login |
| `POST /me/recipes` | Cria um rascunho | Com login |
| `GET /me/recipes/{id}` | Conteúdo no ar, rascunho e histórico | Autor |
| `POST /me/recipes/{id}/draft` | Abre a revisão, ou a que já existe | Autor |
| `PUT /me/recipes/{id}/draft` | Salva | Autor |
| `DELETE /me/recipes/{id}/draft` | Descarta | Autor |
| `POST /me/recipes/{id}/submit` | Envia, com a declaração no corpo | Autor |
| `POST /me/recipes/{id}/withdraw` | Retira da análise | Autor |
| `POST /me/recipes/{id}/archive` | Tira do ar | Autor |
| `GET /admin/submissions` | Fila de análise | Análise |
| `GET /admin/submissions/{id}` | Envio, versão no ar e histórico | Análise |
| `PUT /admin/submissions/{id}/ingredients/{position}` | Liga o nome digitado a um ingrediente | Análise |
| `POST /admin/submissions/{id}/approve` | Publica | Análise |
| `POST /admin/submissions/{id}/refuse` | Recusa, com motivo | Análise |

O que muda nas rotas que já existem:

- `GET /recipes/{id}` passa a dizer a origem da receita e a assinatura.
- `GET /admin/recipes` e `GET /admin/recipes/{id}` mostram receita de membro só se ela está no ar ou arquivada, sem dizer se há revisão.
- As rotas de rascunho e publicação em `/admin/recipes` recusam receita de membro.
- `POST /admin/recipes/{id}/archive` recebe o motivo no corpo, obrigatório em receita de membro.

## No site

| Endereço | Mostra |
| --- | --- |
| `/conta/receitas` | As próprias receitas, com a situação de cada uma |
| `/conta/receitas/nova?prato={slug}` | Criação |
| `/conta/receitas/{id}` | Situação, motivo da recusa, histórico e formulário |
| `/conta/receitas/{id}/previa` | Prévia e envio |
| `/admin/analises` | Fila |
| `/admin/analises/{id}` | Análise e decisão |

- A página do prato leva a "Enviar minha receita". Visitante passa pelo login e volta para a criação.
- `/conta` leva às receitas, e o início da administração mostra quantas esperam análise.
- As telas usam `noindex` e seguem as regras de formulário, conflito e acessibilidade da [administração](catalog-admin.md#no-site).
- Os dados estruturados da receita continuam sem autor.

## Como falha

Além dos erros de [contas](accounts.md#como-falha) e da [administração](catalog-admin.md#como-falha):

| Situação | Resposta | `code` |
| --- | --- | --- |
| Receita de outra pessoa, ou envio que não está em análise | 404 | `not_found` |
| Prato que não existe ou não é visível | 400, em `dishSlug` | `invalid_request` |
| Envio sem a declaração, recusa sem motivo, ou aprovação sem a resposta ou a confirmação sobre carne, ovo ou conserva | 400, com `errors` | `invalid_request` |
| Mudar o que está em análise, ou aprovar com ingrediente não ligado | 409 | `invalid_state` |
| Decidir sobre um envio que foi retirado ou mudou | 409 | `edit_conflict` |
| Rascunhos demais | 409 | `too_many_drafts` |
| Envios demais em 24 horas | 429, com `Retry-After` | `daily_limit_reached` |

## Limites

- 5 envios por conta em 24 horas corridas. Reenvio conta, e retirar ou descartar não devolve o envio.
- 20 rascunhos por conta, somando rascunhos, recusadas e revisões. O que está em análise não conta.
- Os dois são contados no banco, e pedidos simultâneos não passam do limite.
- Valem também para administradores.
- Lista: 20 itens por página, no máximo 50.

## Testes previstos

| O que provar | Tipo |
| --- | --- |
| Cada mudança de estado permitida, e a recusa das outras | Unidade |
| Visitante, autor, outro membro e administrador em cada rota | Integração |
| Rascunho, envio, recusada e revisão nunca saem pela API pública, nem na busca | Integração |
| Texto de membro não enviado não aparece em nenhuma rota de administração | Integração |
| Mudança em receita no ar só aparece depois da aprovação, com o mesmo id | Integração |
| Recusar guarda o motivo, e o autor corrige e reenvia | Integração |
| Ingrediente não ligado impede a aprovação, no Domain e na API | Unidade e integração |
| Aprovar exige a resposta sobre carne, ovo ou conserva | Unidade e integração |
| Aprovar versão antiga ou envio retirado é recusado | Integração |
| Retirar e aprovar ao mesmo tempo: só um vale | Integração |
| Administrador arquiva com revisão aberta, e o autor não | Unidade e integração |
| Prato que não é visível dá o mesmo erro do que não existe | Integração |
| Limites de envio e de rascunho, inclusive com pedidos simultâneos | Integração |
| Exclusão da conta apaga o que não foi publicado e tira a autoria do resto | Integração |
| Exportação só traz as próprias receitas | Integração |
| Nem o autor nem a API pública recebem quem decidiu | Integração |
| As restrições do banco, gravando direto | Integração |
| HTML na receita, na assinatura e no motivo aparece como texto | Navegador |
| Do rascunho ao site, com recusa, correção, aprovação e mudança posterior, só pelas telas | Navegador |
| Telas novas sem violação no axe, nos dois temas | Navegador |

## Fora do escopo

- Aviso por e-mail. O autor acompanha pela conta.
- Administrador mudar o texto de um membro.
- Conversa entre autor e administrador além do motivo.
- Comparar as versões linha a linha.
- Receita para prato que não está no site.
