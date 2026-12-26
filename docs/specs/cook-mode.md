# Modo cozinhar

- **Status:** aceita
- **Relacionadas:** [site público](public-site.md), [catálogo](catalog.md)

## O que faz

Mostra a receita um passo por vez, em letra grande, com timers e a tela acesa. Quem sai ou recarrega a página volta de onde parou, sem perder os timers.

## Quem pode usar

Qualquer pessoa, sem login. O andamento fica só no navegador e nunca é enviado.

## Passos

- Cada tela tem o número do passo, o texto, o timer, se houver, e os botões "Anterior" e "Próximo".
- Ao mudar de passo, o foco vai para o texto novo, e o leitor de tela o anuncia.
- O último passo troca "Próximo" por "Terminei", que encerra a sessão e mostra a tela final. Com timer ativo, pede confirmação antes.
- "Sair" volta à receita e mantém a sessão. Com timer ativo, avisa que ele continua contando, mas só toca no modo cozinhar.
- Com porções diferentes das originais, vale o mesmo [aviso da receita](public-site.md#porções).

## Timers

- Cada passo tem no máximo um timer. Os de passos diferentes podem correr ao mesmo tempo.
- O timer só começa por ação da pessoa e continua ao mudar de passo.
- Os timers ativos ficam visíveis em qualquer passo, com o número do passo e o tempo. Tocar em um leva ao passo dele.

| Estado | Ações |
| --- | --- |
| Parado | Iniciar |
| Correndo | Pausar, zerar |
| Pausado | Continuar, zerar |
| Terminado | Parar o aviso, zerar |

"Zerar" volta ao tempo cheio, com o timer parado.

- O navegador guarda a **hora em que o timer termina**, não uma contagem. Assim, o tempo continua certo depois de recarregar ou de a página ficar em segundo plano.
- Ao terminar, o aviso é visual, sonoro e por vibração, e se repete por até 1 minuto ou até a pessoa parar. Se vários terminam juntos, há um só som, e cada um aparece na tela.
- Timer que terminou com a página fechada ou suspensa aparece como terminado na volta, com há quanto tempo.
- O fim do timer é anunciado ao leitor de tela. A contagem, não.

## Tela acesa

- A tela fica acesa enquanto o modo cozinhar está visível. O pedido é refeito quando a pessoa volta à página, porque o navegador o cancela ao escondê-la.
- Se o navegador recusar ou não tiver o recurso, um aviso curto pede para ajustar o bloqueio de tela do aparelho. O resto funciona.

## Retomada

- A sessão guarda o passo, os timers e as porções, por receita. Se o endereço trouxer `porcoes`, vale o do endereço.
- Voltar ao modo cozinhar abre direto no passo em que a pessoa parou, com a opção "Recomeçar". A página da receita mostra "Continuar do passo N".
- A sessão expira 24 horas depois do último uso.
- Se os passos da receita mudaram, a sessão antiga é descartada, com aviso. Continuar poderia levar ao passo errado.
- Conteúdo guardado inválido é descartado, sem quebrar a página.
- Sem armazenamento disponível, tudo funciona até a página ser fechada.

## Como falha

| Situação | O que acontece |
| --- | --- |
| A conexão cai com a página aberta | Passos e timers continuam. Só recarregar precisa da rede |
| O navegador bloqueia o som | O aviso visual aparece, e o som volta no próximo toque na tela |
| O aparelho não vibra | O aviso visual e o som continuam |
| Receita que não existe ou API fora do ar | O mesmo das [outras páginas](public-site.md#como-falha) |

## Limitações conhecidas

- **Tela bloqueada ou outro app na frente:** o navegador pode suspender a página, e o aviso pode só tocar na volta. O tempo continua certo.
- **Relógio do aparelho:** mudá-lo durante o preparo altera os timers.
- **Duas abas na mesma receita:** vale o que foi gravado por último.
- **Outra receita aberta:** só tocam os timers da receita que está na tela.

## Testes previstos

Os testes de tempo usam relógio controlado, sem esperar de verdade.

| O que provar | Tipo |
| --- | --- |
| Cada mudança de estado do timer, incluindo pausar e continuar | Unidade |
| Dois timers em paralelo, com términos diferentes e no mesmo instante | Unidade |
| Timer que termina com a página fechada volta como terminado | Unidade |
| Sessão expirada, inválida ou de receita que mudou é descartada | Unidade |
| Recarregar no meio mantém passo, porções e timers | Navegador |
| Mudar de passo não interrompe o timer | Navegador |
| A tela acesa é pedida de novo ao voltar à página, e a recusa mostra o aviso | Navegador |
| Receita inteira só com teclado, do primeiro passo à tela final | Navegador |
| Sem violação no axe, com timer correndo e terminado | Navegador |
| Uma receita inteira cozinhada em um celular Android, com timers em paralelo e bloqueio de tela no meio | Manual |

## Fora do escopo

- Alarme garantido com a tela bloqueada ou o navegador fechado.
- Abrir a receita sem conexão.
- Continuar em outro aparelho.
