# Busca

- **Status:** aceita
- **Relacionadas:** [catálogo](catalog.md), [ADR 0004](../adr/0004-postgresql.md), [ADR 0006](../adr/0006-data-access.md)

## O que faz

Acha pratos por obra, episódio, prato ou ingrediente, sem depender de acento e com tolerância a erro de digitação. É pública.

`GET /api/v1/search`

| Parâmetro | Valores | Padrão |
| --- | --- | --- |
| `q` | Texto de até 100 caracteres e 8 palavras | Vazio: lista o catálogo |
| `type` | `Movie` ou `Series` | Todos |
| `anime` | `true` ou `false` | Todos |
| `category` | `Food` ou `Drink` | Todas |
| `page`, `pageSize` | A partir de 1. No máximo 50 por página | 1 e 20 |

## Como o texto é lido

1. Maiúsculas e acentos são ignorados. Pontuação nas bordas das palavras também: `Friends - S05E09` e `friends (t5 e9)` funcionam.
2. Temporada e episódio são reconhecidos em `t5 e9`, `t5e9`, `s5e9`, `5x09` e `temporada 5 episódio 9`. Também vale só um dos dois, como `t5`.
3. Palavras vazias saem: "receita", "de", "do", "da", "o", "a", "filme", "série", "anime", "episódio", "temporada". Se não sobrar nada, elas voltam a valer como texto.
4. O que resta são as palavras da busca. O limite de 8 conta depois desses passos.

## O que é um resultado

Só entra [prato visível](catalog.md#leitura). Para ele aparecer, **uma mesma cena (`Appearance`) precisa atender a tudo**:

- temporada e episódio pedidos são os do episódio dessa cena;
- os filtros `type` e `anime` valem para a obra dessa cena;
- cada palavra bate em pelo menos um destes: nome da **obra dessa cena**, título original dela, nome do prato, `search_terms` do prato ou ingrediente de uma receita **publicada** dele.

Obra, temporada e episódio nunca se combinam entre cenas diferentes. Exemplo com um prato que aparece em duas obras, em "Aurora" (T5 E9) e em "Boreal" (T1 E2):

| Busca | Resultado |
| --- | --- |
| `aurora t5 e9` | Acha |
| `boreal t1 e2` | Acha |
| `aurora t1 e2` | Não acha |
| `boreal t5` | Não acha |
| `aurora boreal` | Não acha: nenhuma cena é das duas obras |

O mesmo vale para os filtros: se só Boreal é anime, `aurora` com `anime=true` não acha nada.

Ingrediente que só existe em receita não publicada não acha o prato. Substituto e texto dos passos não são buscados.

## Erro de digitação

A busca exata, que aceita parte de palavra, vem primeiro. **Só quando ela não acha nada** a aproximada é tentada, com as mesmas regras de cena. Assim, um erro nunca piora uma busca que já funciona.

- A aproximação compara trigramas com `word_similarity` e aceita só valores acima de 0,5.
- Vale para palavras de 4 letras ou mais. As menores continuam exatas.
- Temporada, episódio e filtros nunca são aproximados.

O corte veio de um ensaio no PostgreSQL 18: "lamem" fica com 0,67 de "lamen", "ratatuille" com 0,64 de "ratatouille" e "omelte" com 0,57 de "omelete". Pares sem relação ficam nele ou abaixo: "lamem" e "em lata" têm exatamente 0,50, e "bacon" e "balcão", 0,33.

**Limitação conhecida:** erro no começo ou no meio de palavra curta e letras trocadas podem não ser encontrados. "becon" e "freinds" ficam com 0,33, o mesmo valor de pares sem relação. Baixar o corte traria pratos errados.

## Resposta

```json
{
  "items": [
    {
      "slug": "exemplo",
      "name": "Prato de exemplo",
      "category": "Food",
      "illustration": "exemplo",
      "appearance": {
        "title": { "slug": "aurora", "name": "Aurora", "type": "Series", "isAnime": false, "year": null },
        "season": 5,
        "episode": 9
      }
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1,
  "approximate": false
}
```

- Cada prato aparece uma vez, com uma cena que atendeu à busca. Se várias atenderam, vale a primeira por nome da obra, temporada, episódio e id.
- `approximate` avisa que o resultado veio da busca aproximada.
- Ordem: palavra encontrada no nome do prato, depois no nome da obra, depois no resto. O desempate é nome e slug, então a paginação é estável.
- O texto da cena não vem aqui, porque pode ter spoiler.
- Tem `ETag`, como as [leituras do catálogo](catalog.md#leitura).

## Como falha

| Situação | Resposta |
| --- | --- |
| Nada encontrado, ou página além do fim | 200 com `items` vazio |
| Texto ou número de palavras acima do limite, filtro ou página inválidos | 400, `invalid_request`. Traz o campo, exceto quando o valor nem é do tipo esperado, como `page=abc` |
| Banco fora do ar ou consulta acima do tempo limite | 503, `service_unavailable` |

## Índice

As colunas de busca de obra, prato e ingrediente são geradas pelo banco, em minúsculas e sem acento, com índice GIN de trigramas. Por serem geradas, nunca ficam desatualizadas. A busca exata pode usar o índice. A aproximada lê a tabela toda, e por isso só roda quando a exata não acha nada.

Coluna gerada exige função `IMMUTABLE`, e `unaccent` não é. Uma função própria a envolve, **com o esquema explícito em tudo**: na função, no dicionário e nas chamadas.

```sql
public.unaccent('public.unaccent'::regdictionary, lower(value))
```

Isso é necessário porque o `pg_dump` restaura com o `search_path` vazio. No ensaio, a versão com esquema foi restaurada, e a versão sem esquema falhou com `function unaccent(unknown, text) does not exist`. Um backup que não restaura só seria descoberto na emergência, por isso há um teste.

`IMMUTABLE` é uma promessa nossa ao banco: se o dicionário do `unaccent` mudar, as colunas precisam ser regeradas.

O texto recebido vai sempre como parâmetro, com `%`, `_` e `\` escapados.

## Testes previstos

| O que provar | Tipo |
| --- | --- |
| Leitura do texto: cada formato de episódio, palavras vazias e limites | Unidade |
| Prato em duas obras: todas as linhas da tabela de exemplo, mais os filtros `type` e `anime` cruzados | Integração |
| O mesmo cruzamento na busca aproximada, como `aurorra t1 e2` | Integração |
| A cena devolvida é a que atendeu à busca | Integração |
| Acento e maiúscula não mudam o resultado | Integração |
| Erro de digitação acha o prato e marca `approximate`. Com resultado exato, a aproximada não roda | Integração |
| Ingrediente só de receita não publicada não acha o prato, em cada estado | Integração |
| `pg_dump` e restauração em banco vazio: comando sem erro, e a busca devolve o mesmo resultado | Integração |
| Texto com SQL, `%`, `_` e `\`: tratado como texto, nunca 500 | Integração |
| Paginação sem repetir nem pular prato | Integração |

### Aceite, com a carga de desenvolvimento

- `friends t5 e9`, `lamen` e `bacon` acham o prato certo, e só ele. O episódio foi confirmado pelas [regras de fontes](catalog.md#fontes).
- `lamem`, `ratatuille` e `omelte` acham o prato certo na busca aproximada.

## Fora do escopo

- Tela de busca.
- Busca por ano, por cena ou pelo texto dos passos.
- Sugestões enquanto a pessoa digita.
