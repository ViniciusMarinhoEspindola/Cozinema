# Site público

- **Status:** aceita
- **Relacionadas:** [catálogo](catalog.md), [busca](search.md), [modo cozinhar](cook-mode.md), [ADR 0008](../adr/0008-web-rendering.md)

## O que faz

Permite achar um prato, ver de que cena ele é, escolher uma receita e ajustá-la antes de cozinhar. É pensado primeiro para o celular.

## Quem pode usar

Qualquer pessoa, sem login. O site só mostra o que a API pública devolve.

## Páginas

| Endereço | Mostra |
| --- | --- |
| `/` | Busca, prato do dia e grade de pratos |
| `/busca` | Resultado da busca, com filtros e paginação |
| `/obras/{slug}` | Obra e seus pratos, com paginação |
| `/pratos/{slug}` | Ilustração, cenas e lista de receitas |
| `/receitas/{id}` | Receita completa |
| `/receitas/{id}/cozinhar` | [Modo cozinhar](cook-mode.md) |
| `/entrar` e `/conta` | [Login e conta](accounts.md) |

O slug e o id são os da API.

### Início

- O **prato do dia** é escolhido pela data de São Paulo entre os pratos da primeira página da busca sem texto. No mesmo dia, todos veem o mesmo prato. Se o catálogo mudar, a escolha pode mudar também.
- Ele não se repete na grade.

### Busca

- Acontece ao enviar o formulário, e funciona sem JavaScript.
- Tudo fica no endereço, que pode ser compartilhado:

| Parâmetro | Valores |
| --- | --- |
| `q` | Texto da busca |
| `filtro` | `filmes`, `series`, `animes` ou `bebidas`. Sem ele, mostra tudo |
| `pagina` | A partir de 1 |

- `filmes` e `series` usam o tipo da obra, e `animes`, a marca de anime. Um filme de anime aparece nos dois.
- Filtro ou página inválidos são ignorados, e vale o padrão. Texto recusado pela API mostra o limite, sem apagar o que foi digitado.
- Mudar o texto ou o filtro volta à primeira página.
- Quando a API responde `approximate`, a página avisa que mostra resultados parecidos.

### Prato

- A cena pode ter spoiler. Ela começa fechada, com o aviso "Mostrar a cena (contém spoiler)", e só abre por ação da pessoa. O texto não entra em metadados nem em dados estruturados.
- Cena sem descrição não mostra o botão.
- Cada receita da lista mostra nome, descrição, tempo, dificuldade, número de passos e se tem álcool.

### Onde aparece

O texto curto junto do prato segue a obra: "Filme, 2001", "Série, T5 E9" ou, em série de anime, "Anime, T1 E1". Ano, temporada ou episódio vazio não aparece.

## Receita

### Porções

- Começa com as porções da receita e vai de 1 a 12. Receita feita para mais de 12 tem como máximo o próprio número.
- O número escolhido fica no endereço, em `?porcoes=`, e segue para o modo cozinhar e de volta. Valor inválido é ignorado.
- Só as quantidades dos ingredientes mudam. Quando as porções são diferentes das originais, um aviso diz que os textos dos passos, os tempos e os timers são os da receita original, porque um passo pode citar uma quantidade.

### Quantidades

| Caso | Exibição |
| --- | --- |
| Vazia | "a gosto" |
| Grama e mililitro | Número inteiro, no mínimo 1 |
| Outras, a partir de 20 | Número inteiro |
| Outras, perto de ¼, ⅓, ½, ⅔ ou ¾ (até 0,05) | Fração, como "1½" |
| Outras | Uma casa decimal, com vírgula |
| Menor que 0,1 depois do ajuste | "menos de 0,1". Nunca zero |

A unidade é traduzida e vai para o plural a partir de 2. O nome do ingrediente aparece como veio da API, sem flexão.

### Substitutos, alérgenos e álcool

- O substituto aparece junto do ingrediente: "Não achou? Use …".
- Os alérgenos conhecidos aparecem sempre, por extenso. `Cereals` vira "trigo, centeio, cevada ou aveia".

| Situação na API | O que a página diz |
| --- | --- |
| `Incomplete` | Que a lista está incompleta, mesmo quando não há nenhum conhecido |
| `Complete`, com alérgenos | A lista |
| `Complete`, sem alérgenos | Que nenhum alérgeno da lista usada foi identificado |

- Em todos os casos, a página pede para conferir os rótulos. Se há substituto, avisa que ele não foi considerado.
- Receita com álcool mostra um aviso para maiores de 18 anos. É só um aviso, sem confirmação de idade.

### Minuto da cena

- Só aparece quando a API devolve `startsAtSeconds`. Sem ele, o bloco inteiro some, sem dizer que falta.
- A receita não traz as cenas, então a página também consulta o prato. Se essa consulta falhar, a receita continua na tela, sem o bloco.
- Cada cena conferida ganha uma linha, com a obra, o episódio e a versão da mídia, quando houver.
- O cálculo usa o tempo total da receita, para a comida ficar pronta quando a cena chega. O resultado é arredondado para o minuto anterior, para nunca atrasar.

| Minuto da cena | Preparo | O que diz |
| --- | --- | --- |
| 62:30 | 15 min | Dê o play e comece a cozinhar aos 47 min |
| 15:00 | 15 min | Dê o play e comece a cozinhar na mesma hora |
| 3:30 | 10 min | Comece a cozinhar 7 min antes do play |
| 80:00 | 15 min | Dê o play e comece a cozinhar aos 65 min (1h05) |

## Aparência

- Cores, espaços e fontes ficam em tokens, tirados do protótipo.
- Tema claro ou escuro, conforme o aparelho.
- As fontes são servidas pelo próprio site.
- A ilustração vem da chave `illustration`. Chave desconhecida mostra um desenho genérico.

## Acessibilidade

WCAG 2.2, nível AA:

- tudo funciona só com teclado, com foco visível;
- alvos de toque têm ao menos 44 px;
- a ilustração é decorativa, e o nome do prato está sempre em texto;
- a mudança de porções é anunciada ao leitor de tela;
- animação respeita a preferência por menos movimento.

## Buscadores

- Prato, obra e receita têm título, descrição, endereço canônico e imagem de compartilhamento próprios. A imagem é gerada da ilustração.
- O endereço canônico não leva `porcoes`.
- `/busca` e o modo cozinhar usam `noindex`.
- `/sitemap.xml` lista início, obras, pratos e receitas públicos. Se a API falhar, ele responde com erro, nunca com uma lista vazia ou parcial.
- A receita tem dados estruturados do tipo `Recipe`, com as porções originais. Não inventa autor, nota nem foto.
- O endereço do site vem de configuração.

## Como falha

| Situação | O que a pessoa vê |
| --- | --- |
| Carregando | O formato da página, sem conteúdo falso |
| Busca sem resultado | Mensagem e caminho para ver todos os pratos |
| Página além do fim | O mesmo da busca sem resultado, com link para a primeira página |
| Endereço que não existe ou não é público | "Não encontrado", igual nos dois casos |
| API fora do ar ou lenta | Aviso e botão para tentar de novo, sem detalhe interno |

O status HTTP desses casos está no [ADR 0008](../adr/0008-web-rendering.md).

## Limites

- 20 pratos por página.
- Cada consulta à API espera no máximo 10 segundos. É mais que os 8 segundos por consulta ao banco, para o erro da API chegar antes.

## Testes previstos

| O que provar | Tipo |
| --- | --- |
| Cada linha da tabela de quantidades, com plural e porções nos limites | Unidade |
| Cálculo de quando começar: antes, na hora, depois e com segundos | Unidade |
| Prato do dia: mesmo no dia inteiro, troca à meia-noite de São Paulo, catálogo vazio | Unidade |
| Filtros e página do endereço, válidos e inválidos | Unidade |
| Alérgenos nas três situações, com e sem substituto | Unidade |
| Cena sem minuto não mostra o bloco. Com minuto fictício, mostra | Unidade |
| Dados estruturados com `</script>` no texto continuam sendo texto | Unidade |
| Cliente da API: 200, 404, 400, 503 e tempo esgotado | Unidade |
| Buscar, abrir o prato, revelar a cena e abrir a receita | Navegador |
| Mudar as porções e recarregar mantém a escolha | Navegador |
| Busca funciona com JavaScript desligado | Navegador |
| Endereço inexistente mostra "Não encontrado" e tem `noindex` | Navegador |
| Páginas principais sem violação no axe, nos dois temas | Navegador |
| O site mostra o aviso com a API fora do ar | Ambiente completo |

## Fora do escopo

- Login e conta, descritos em [contas](accounts.md).
- Envio de conteúdo.
- Resultado enquanto a pessoa digita.
- Ajustar textos, tempos e timers às porções.
- Foto de prato e imagem da obra.
