# Administração do catálogo

- **Status:** aceita
- **Relacionadas:** [catálogo](catalog.md), [contas](accounts.md), [ADR 0009](../adr/0009-browser-api-access.md), [ADR 0010](../adr/0010-roles-and-sessions.md)

## O que faz

Permite manter o catálogo inteiro pelo site: obras, episódios, ingredientes, pratos, cenas, minutos e receitas.

## Quem pode usar

Só `Administrator`. Em qualquer rota de `/api/v1/admin`, visitante recebe 401 e membro recebe 403, exista ou não o item pedido.

## Regras comuns

- As regras de cada campo são as do [catálogo](catalog.md#modelo).
- **Obra, episódio, ingrediente, prato e cena** mudam no site assim que são salvos. **Receita** só muda quando o rascunho é publicado.
- Todo item traz uma versão, devolvida ao salvar, apagar ou publicar. Se outra pessoa mudou o item antes, a resposta é 409 e nada é gravado. O site mantém o que foi digitado e oferece recarregar.
- O slug só muda enquanto a obra ou o prato não é [visível](catalog.md#leitura), para não quebrar links.
- Só se apaga o que não está em uso:

| Item | Não pode ser apagado se |
| --- | --- |
| Obra | Tem episódio ou cena |
| Episódio | Tem cena |
| Ingrediente | Está em alguma receita, inclusive rascunho |
| Prato | Tem receita |
| Cena | É a única de um prato visível |
| Receita | Já foi publicada. Nesse caso, ela é arquivada |

- Uma série com episódios não pode virar filme.
- A ilustração é escolhida entre as que já fazem parte do site.

## Receita

### Rascunho único

Toda edição de receita acontece em um rascunho separado do que está no ar. **Cada receita tem no máximo um rascunho.**

```mermaid
stateDiagram-v2
    state "Rascunho novo" as novo
    state "No ar" as ar
    state "No ar, com rascunho" as editando
    state "Arquivada" as arquivada
    [*] --> novo: criar
    novo --> ar: publicar
    novo --> [*]: descartar
    ar --> editando: editar
    editando --> ar: publicar ou descartar
    ar --> arquivada: arquivar
```

- **Editar** uma receita no ar cria o rascunho com uma cópia dela. Se já existe um, ele é aberto, sem criar outro.
- **Salvar** grava só o rascunho. O público continua vendo a versão anterior. O rascunho pode ser salvo sem ingredientes ou passos.
- **Publicar** troca o conteúdo no ar pelo do rascunho, de uma vez, e apaga o rascunho. O id e o endereço da receita não mudam.
- **Descartar** apaga o rascunho, com confirmação. A receita no ar não muda. Se ela nunca foi publicada, deixa de existir.
- **Arquivar** tira a receita do ar, com confirmação, e é definitivo. Com rascunho aberto, a resposta é 409: publique ou descarte antes.

### Validação antes de publicar

- Publicar é um passo separado de salvar, feito a partir de uma prévia: a receita como o público a verá, com alérgenos e aviso de álcool.
- A publicação leva a versão que foi mostrada na prévia. Se o rascunho mudou depois disso, a resposta é 409.
- São exigidos ao menos um ingrediente e um passo.
- Se o prato ainda não tem cena, a prévia avisa que ele continuará fora do site.

### Rascunho esquecido

- O início da administração lista os rascunhos abertos, do mais antigo para o mais novo, com a data da última edição.
- A lista de receitas e a página de edição mostram quando há mudanças não publicadas.

## Minuto da cena

- Conferir é um passo separado de preencher, e exige **minuto e versão da mídia**, como "Blu-ray, versão estendida".
- A API grava a data e quem conferiu. A data é a do servidor.
- Mudar o minuto, a versão, a obra ou o episódio desfaz a conferência, e o minuto sai do site.
- Quem conferiu nunca aparece na API pública.

## Rotas

Todas em `/api/v1/admin`.

- Listas têm paginação e busca por parte do nome, em `q`.
- `PUT` substitui todos os campos. `PUT` e `DELETE` levam a versão em `?version=`.
- `publish` e `archive` levam a versão em `?version=`, e não têm corpo. `publish` leva a do rascunho, e `archive`, a da receita.
- `verify-timing` também leva a versão, e não tem corpo. Quem conferiu vem da sessão. Sem minuto ou sem versão da mídia, a resposta é 409 `invalid_state`.
- `PUT` e `DELETE` do rascunho levam a versão dele, que é separada da versão da receita no ar.
- O prato de uma receita é escolhido ao criar e não muda. A tela mostra o slug, porque dois pratos podem ter o mesmo nome.
- O erro em uma linha da receita diz qual é: `ingredients[2].quantity`.
- A busca de receitas procura no nome da receita e no do prato.
- Mudar um episódio devolve a obra inteira, e mudar uma cena devolve o prato inteiro, já com as versões novas.

| Rota | Métodos |
| --- | --- |
| `/titles`, `/ingredients`, `/dishes` | `GET`, `POST` |
| `/titles/{id}`, `/ingredients/{id}`, `/dishes/{id}` | `GET`, `PUT`, `DELETE` |
| `/titles/{id}/episodes` | `POST` |
| `/episodes/{id}` | `PUT`, `DELETE` |
| `/dishes/{id}/appearances` | `POST` |
| `/appearances/{id}` | `PUT`, `DELETE` |
| `/appearances/{id}/verify-timing` | `POST` |
| `/recipes` | `GET`, com filtro de rascunho aberto em `hasDraft`, e `POST` |
| `/recipes/{id}` | `GET`, com o conteúdo no ar e o do rascunho |
| `/recipes/{id}/draft` | `POST` abre, `PUT` salva, `DELETE` descarta |
| `/recipes/{id}/publish` | `POST` |
| `/recipes/{id}/archive` | `POST` |

## No site

- As telas ficam em `/admin` e usam `noindex`. Visitante é levado ao login, e membro vê que não tem acesso. Quem protege os dados é a API.
- Funcionam no celular e só com teclado, com as mesmas exigências de [acessibilidade](public-site.md#acessibilidade) do site público.
- O erro de cada campo aparece junto dele, e o foco vai para o primeiro. O site confere antes o que dá, como campo obrigatório e formato, mas quem decide é a API.
- Seguir um link ou fechar a página com mudanças não salvas pede confirmação, e sair descarta todas as da página. O que já foi enviado ainda pode ser gravado e, se isso termina antes da escolha, o link é seguido. No botão de voltar do navegador, o que foi digitado continua lá ao avançar de novo.
- Se a API não responde, ou se a sessão terminou, o que foi digitado continua na tela, mesmo quando só a atualização da página falha. O conflito depois de um envio sem resposta avisa que a mudança pode ter sido a da própria pessoa.
- O endereço é sugerido a partir do nome.
- Obra é escolhida por busca, sem carregar a lista inteira. Tipo e ano diferenciam as de mesmo nome.
- O minuto é digitado como `62:30` ou `1:02:30`. A conferência fica na cena, espera a página mostrar o que acabou de ser salvo, pede confirmação e vale para o que está salvo, não para o que está sendo digitado.
- **Receita:** a página mostra a situação e, com rascunho aberto, o formulário. "Salvar rascunho" nunca muda o site, e o aviso depois de salvar diz isso.
- Ingredientes e passos são linhas que podem subir, descer e sair, também só com teclado. O erro aparece na linha certa.
- A quantidade aceita vírgula e recusa ponto de milhar, como em `1.500`, e o timer é digitado como `8:00`. Dizer se a receita leva álcool é obrigatório, sem resposta marcada de início.
- A prévia usa o mesmo componente da página pública e mostra o que está salvo. Publicar só existe nela. Se o rascunho mudou, ela é atualizada, uma confirmação aberta se fecha, e é preciso confirmar de novo.
- `/conta` leva o administrador a `/admin`.

| Endereço | Mostra |
| --- | --- |
| `/admin` | Rascunhos abertos, do mais antigo ao mais novo, e as seções |
| `/admin/obras`, `/admin/ingredientes`, `/admin/pratos`, `/admin/receitas` | Lista com busca e paginação. A de receitas filtra as que têm rascunho, em `?rascunho=sim` |
| `/admin/obras/nova`, `/admin/ingredientes/novo`, `/admin/pratos/novo`, `/admin/receitas/nova` | Criação |
| `/admin/obras/{id}` | Obra e seus episódios |
| `/admin/ingredientes/{id}` | Ingrediente e seus alérgenos |
| `/admin/pratos/{id}` | Prato, suas cenas e a conferência do minuto |
| `/admin/receitas/{id}` | Situação, rascunho, descartar e arquivar |
| `/admin/receitas/{id}/previa` | Prévia do rascunho e publicar |

## Como falha

Além dos erros de [contas](accounts.md#como-falha):

| Situação | Resposta | `code` |
| --- | --- | --- |
| Campo inválido | 400, com `errors` | `invalid_request` |
| Item que não existe | 404 | `not_found` |
| Item mudou desde que foi aberto | 409 | `edit_conflict` |
| Slug, episódio ou nome de ingrediente repetido, ou cena idêntica no mesmo prato | 409 | `already_exists` |
| Item em uso | 409 | `in_use` |
| Ação que o estado atual não permite | 409, com `errors` se a causa é um campo | `invalid_state` |

## Limites

- Receita: até 30 passos e 100 ingredientes.
- Lista: 20 itens por página, no máximo 50.

## Testes previstos

| O que provar | Tipo |
| --- | --- |
| Visitante, membro e administrador em cada rota | Integração |
| Visitante vai ao login e membro não tem acesso, em cada tela de `/admin` | Navegador |
| Edição de receita no ar não aparece na página, no prato nem na busca até publicar | Integração |
| Publicar troca o conteúdo e mantém o id. Descartar não muda nada no ar | Integração |
| Duas aberturas simultâneas geram um só rascunho, garantido também pelo banco | Integração |
| Publicar com versão antiga, sem ingrediente ou sem passo é recusado | Unidade e integração |
| Rascunho nunca sai pela API pública, nem pelo próprio id | Integração |
| Arquivar com rascunho aberto é recusado | Unidade e integração |
| Conferência exige minuto e versão, e cada mudança listada a desfaz | Unidade e integração |
| Slug travado depois de visível | Integração |
| Cada linha da tabela do que não pode ser apagado | Integração |
| Duas edições do mesmo item: a segunda recebe 409 | Integração |
| Salvar de novo, apagar logo depois de salvar ou conferir o minuto enquanto digita não gera conflito com a própria mudança | Navegador |
| Cena idêntica a outra do prato é recusada ao adicionar e ao mudar | Unidade, integração e navegador |
| Criar obra, prato, cena e receita, publicar, achar no site, mudar e arquivar, só pelas telas | Navegador |
| Prévia antiga não publica o que não foi visto | Navegador |
| Mover e remover linhas mantém o que foi digitado em cada uma | Navegador |
| Telas de administração sem violação no axe, nos dois temas | Navegador |

## Fora do escopo

- Envio de receita por membros.
- Comparar o rascunho com a versão no ar, linha a linha.
- Histórico das versões publicadas e volta a uma delas.
- Reativar receita arquivada.
- Envio de imagem ou de ilustração.
