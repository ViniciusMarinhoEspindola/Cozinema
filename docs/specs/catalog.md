# Catálogo

- **Status:** aceita
- **Relacionadas:** [busca](search.md), [ADR 0006](../adr/0006-data-access.md), [ADR 0007](../adr/0007-migrations-and-database-roles.md)

## O que faz

Guarda obras, episódios, pratos, cenas, receitas, ingredientes e passos, e permite que qualquer pessoa leia a parte publicada.

O prato da cena e a receita são separados: um prato existe uma vez e pode ter várias receitas.

## Modelo

| Entidade | Campos | Regras |
| --- | --- | --- |
| `Title` | slug, name, original_name, type, is_anime, year | Slug único. `type` é `Movie` ou `Series`. Anime é uma marca separada: uma obra pode ser filme e anime. Ano pode ficar vazio |
| `Episode` | title_id, season, number | Só em série. Temporada e número positivos, combinação única por obra |
| `Dish` | slug, name, category, illustration, search_terms | Slug único. `category` é `Food` ou `Drink`. `illustration` é uma chave interna. `search_terms` só serve à busca |
| `Appearance` | dish_id, title_id, episode_id, scene, starts_at_seconds, media_version, timing_status, verified_at, verified_by | Liga o prato à obra. O episódio é da mesma obra, e fica vazio em filme ou quando não foi confirmado |
| `Recipe` | dish_id, name, description, servings, minutes, difficulty, contains_alcohol, status, edited_at, revision_of_id | Porções e minutos positivos. Só `Published` é pública. Ver [mudanças em receita publicada](#mudanças-em-receita-publicada) |
| `RecipeIngredient` | recipe_id, position, ingredient_id, quantity, unit, note, substitute | Até 100 por receita. Quantidade positiva, com até 3 casas decimais, ou vazia ("a gosto"). Unidade só com quantidade, e vazia para o que se conta, como ovos. Substituto é texto livre |
| `RecipeStep` | recipe_id, position, text, timer_seconds | De 1 a 30 passos. Timer positivo ou vazio |
| `Ingredient` | name, allergens, allergens_reviewed | Nome único. Ver [alérgenos](#alérgenos) |

- IDs são UUID v7. Enums são texto, com `CHECK` no banco.
- `unit` é uma lista fechada em inglês. O site traduz.
- Todo texto tem tamanho máximo, definido na entidade. Texto em branco conta como vazio.
- As regras ficam no Domain. O que o banco consegue garantir também vira restrição: chaves, unicidade, `CHECK` e a chave composta `(episode_id, title_id)`, que impede ligar uma cena ao episódio de outra obra. Os limites de 30 passos e 100 ingredientes são garantidos por `CHECK` na posição.

### Estados da receita

| De | Para |
| --- | --- |
| `Draft` | `Pending`, com ao menos um ingrediente e um passo |
| `Pending` | `Published` ou `Rejected` |
| `Published` | `Archived` |

Qualquer outra mudança é recusada. O conteúdo só muda em `Draft`.

### Mudanças em receita publicada

O conteúdo de uma receita `Published` só muda por uma **revisão**: outra linha de `recipes`, com cópia do conteúdo e `revision_of_id` apontando para a receita original. O fluxo está na [administração](catalog-admin.md#rascunho-único).

- Cada receita tem no máximo uma revisão, por índice único em `revision_of_id`.
- Uma revisão é sempre `Draft`, por `CHECK`. Por isso, nunca é pública.
- Publicar copia o conteúdo da revisão para a receita, que mantém o id, e apaga a revisão.

### Minuto da cena

`timing_status` é `Unverified` ou `Verified`. `Verified` exige minuto, versão da mídia e data de conferência, no Domain e no banco. `verified_by` é a conta de quem conferiu: nunca é público, e fica vazio se ela for excluída. Mudar o minuto, a versão, a obra ou o episódio desfaz a conferência. A API só devolve o minuto quando ele está `Verified`. Caso contrário, o campo não vem na resposta, mesmo que exista no banco.

### Álcool

`contains_alcohol` é obrigatório e não tem valor padrão: quem cadastra a receita precisa responder. Vale para qualquer ingrediente principal com álcool, inclusive vinho que vai ao fogo. Aparece na receita completa e no resumo dela na página do prato.

### Alérgenos

A lista é fechada e segue o Anexo III da RDC 727/2022 da Anvisa, sem o látex, que não é ingrediente:

- trigo, centeio, cevada e aveia;
- crustáceos, ovos, peixes, amendoim, soja e leite;
- amêndoa, avelã, castanha-de-caju, castanha-do-brasil, macadâmia, noz, pecã, pistache, pinoli e castanha.

A norma está em revisão na Anvisa. Confira o texto vigente antes de preencher os ingredientes.

O ingrediente guarda duas informações separadas: `allergens`, com os alérgenos conhecidos, e `allergens_reviewed`, que diz se a lista está completa. Nenhuma tem valor padrão.

| `allergens` | `allergens_reviewed` | Significado |
| --- | --- | --- |
| `{}` | `false` | Ninguém revisou |
| `{Cereals}` | `false` | Contém trigo, e pode conter mais. É o caso de produto que varia por marca, como pão de forma |
| `{}` | `true` | Revisado, sem alérgeno da lista |
| `{Eggs, Milk}` | `true` | Revisado, contém só esses |

A receita resume os seus ingredientes. **Basta um não revisado para a receita inteira voltar como `Incomplete`.** Os alérgenos já conhecidos continuam na resposta, porque escondê-los seria pior.

O substituto é texto livre e não entra na conta. A resposta diz isso em um campo próprio, para o site mostrar:

```json
"allergens": {
  "reviewStatus": "Incomplete",
  "contains": ["Eggs", "Milk"],
  "substitutesCovered": false
}
```

`substitutesCovered` é sempre `false` enquanto o substituto for texto livre. Vem em toda receita, com ou sem substituto.

## Quem pode usar

A leitura é pública. Qualquer outro endpoint exige login por padrão: sem sessão, a resposta é 401. Um teste lista todos os endpoints e falha se algum for público sem estar na lista esperada.

## Leitura

| Rota | Devolve |
| --- | --- |
| `GET /api/v1/titles/{slug}` | Obra e seus pratos visíveis, com paginação (`page`, `pageSize`) |
| `GET /api/v1/dishes/{slug}` | Prato, cenas e resumo das receitas publicadas |
| `GET /api/v1/recipes/{id}` | Receita publicada, com ingredientes, passos, álcool e alérgenos |

**Prato visível** é o que tem ao menos uma receita publicada e uma cena. Os outros não aparecem em lugar nenhum. Obra sem prato visível também não.

- O resumo da receita traz id, nome, descrição, porções, minutos, dificuldade, quantidade de passos e `containsAlcohol`.
- `search_terms` e o estado da receita nunca saem na resposta.
- A descrição da cena pode ter spoiler. A API a devolve em `scene`, e cabe ao site escondê-la.
- Respostas têm `ETag`. Requisição com `If-None-Match` igual recebe 304. O cliente pode guardar a resposta, mas confere se ela mudou antes de usar. Erros nunca são guardados.

## Como falha

Todo erro usa `ProblemDetails` com `code` estável e `traceId`, sem detalhe interno.

| Situação | Resposta | `code` |
| --- | --- | --- |
| Slug, id ou endereço que não existe, ou que existe e não é público | 404 | `not_found` |
| `page` ou `pageSize` inválido | 400 | `invalid_request` |
| Sem login em rota protegida | 401 | `unauthenticated` |
| Banco fora do ar ou consulta acima do tempo limite | 503 | `service_unavailable` |
| Erro inesperado | 500 | `internal_error` |

O erro 400 traz `errors`, com os campos recusados, quando o valor é um número fora do limite.

O 404 é igual nos dois casos da primeira linha, para não revelar que um rascunho existe.

## Limites

- Listas em ordem alfabética do português: "Água" vem antes de "Arroz".
- Lista: 20 itens por página, no máximo 50. A página vai até 10.000.
- Consulta ao banco: tempo limite definido no [ADR 0007](../adr/0007-migrations-and-database-roles.md).

## Carga de desenvolvimento

Sete pratos servem para desenvolver e demonstrar. O comando `seed`:

- roda com o usuário restrito da API;
- identifica obra e prato pelo slug, e ingrediente pelo nome, e só insere o que falta. Rodar de novo não duplica nem sobrescreve o que foi editado;
- trata o prato como unidade: obra, cenas, receitas e ingredientes só entram junto com um prato novo. Assim, o que foi renomeado ou apagado não volta;
- grava tudo em uma transação, ou nada;
- recusa o ambiente de produção, a menos que receba `--allow-production`.

### Fontes

Dado de obra só entra com fonte conferida:

- **Ano, temporada e episódio:** uma fonte oficial ou duas independentes. Se discordarem, o campo fica vazio.
- **Numeração:** exibição, disco e streaming podem numerar diferente. A numeração usada é registrada.
- **Cena:** texto curto e próprio, só com o que a fonte confirma. Sem cópia de sinopse ou diálogo. Sem fonte clara, fica vazia.
- **Minuto:** sempre vazio e `Unverified`.

O pull request da carga traz uma tabela com prato, dado, valor, link e situação (confirmado, divergente ou vazio). Traz também os alérgenos propostos por ingrediente. Produto que varia por marca entra só com os alérgenos certos e como não revisado. Os dois passam por revisão humana antes do merge.

## Testes previstos

| O que provar | Tipo |
| --- | --- |
| Cada regra do modelo, com o caso válido e o inválido | Unidade |
| Cada restrição do banco, gravando direto e sem passar pelo Domain | Integração |
| Receita em cada estado que não é `Published`: 404 na própria rota e ausente do prato e da obra | Integração |
| Prato só com rascunho e prato sem cena: 404 e ausente da obra | Integração |
| Minuto preenchido e `Unverified`: não aparece na resposta | Integração |
| Todos os ingredientes revisados: `Complete`. Um não revisado entre vários: `Incomplete`, com os conhecidos em `contains` | Unidade e integração |
| Lista vazia não revisada e lista vazia revisada dão resultados diferentes | Integração |
| `substitutesCovered: false` presente em receita com e sem substituto | Integração |
| `containsAlcohol` verdadeiro e falso, na receita e no resumo. Gravar sem o valor é recusado pelo banco | Integração |
| Endpoint sem marcação devolve 401, e as rotas públicas são só as esperadas | Integração |
| Banco fora do ar e consulta lenta: 503 sem detalhe interno | Integração |
| Carga: duas execuções, edição preservada, recusa em produção | Integração |
| Na carga, toda receita com ingrediente alcoólico tem `contains_alcohol` verdadeiro | Integração |

## Fora do escopo

- Criar ou editar o catálogo pela API.
- Telas do site.
- Login, descrito em [contas](accounts.md).
