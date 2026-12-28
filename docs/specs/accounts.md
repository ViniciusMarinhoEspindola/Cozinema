# Contas e sessão

- **Status:** aceita
- **Relacionadas:** [administração do catálogo](catalog-admin.md), [ADR 0005](../adr/0005-google-login.md), [ADR 0009](../adr/0009-browser-api-access.md), [ADR 0010](../adr/0010-roles-and-sessions.md)

## O que faz

Permite entrar com a conta Google, sair, ver os próprios dados, baixá-los e excluir a conta.

## Quem pode usar

| Papel | Pode |
| --- | --- |
| Visitante | Ler o que é público e entrar |
| `Member` | O mesmo, e cuidar da própria conta |
| `Administrator` | O mesmo, e [cuidar do catálogo](catalog-admin.md) |

Qualquer conta Google entra como `Member`.

## Dados guardados

| Campo de `User` | Regra |
| --- | --- |
| `google_subject` | Identifica a conta. Único |
| `email` | Atualizado a cada login. Nunca aparece no site para outra pessoa |
| `display_name` | Vem do Google, atualizado a cada login, com até 100 caracteres. Sem nome, vira "Membro" |
| `role` | `Member` ou `Administrator` |
| `created_at` | Data do primeiro login |

A conta é reconhecida só por `google_subject`, nunca pelo e-mail. Nenhum token do Google é guardado.

## Rotas

| Rota em `/api/v1` | O que faz | Acesso |
| --- | --- | --- |
| `GET /auth/login` | Leva ao Google. `returnUrl` diz para onde voltar | Público |
| `GET /auth/callback` | Recebe a resposta do Google e abre a sessão | Público |
| `POST /auth/logout` | Encerra a sessão neste navegador | Com login |
| `GET /me` | Nome, e-mail e papel | Com login |
| `GET /me/export` | Baixa os próprios dados, em JSON | Com login |
| `DELETE /me` | Exclui a conta | Com login |

## Entrar

- `returnUrl` só aceita caminho do próprio site. Qualquer outro valor leva ao início.
- Se a pessoa cancelar ou o Google falhar, ela volta ao site com um aviso, sem sessão.
- Sem as credenciais do Google configuradas, a API sobe normalmente, e o login volta ao site com o aviso de que está indisponível.

## Papéis

- O primeiro administrador vem da configuração `Administration:FirstAdministratorEmail`. No login, a conta com esse e-mail, verificado pelo Google, vira `Administrator` **se ainda não houver nenhum**.
- Depois disso, o papel só muda com o comando `set-role <e-mail> <papel>`. Ele recusa e-mail sem conta, ou com mais de uma.
- A mudança vale na requisição seguinte, sem novo login.
- Não há rota nem tela para mudar papel.

## Sessão

- Dura 14 dias e é renovada com o uso.
- Continua válida quando a API reinicia ou é atualizada.
- A cada requisição com login, a API confere se a conta existe e qual é o papel dela.

## Exportar e excluir

- A exportação traz todos os campos de `User` e os minutos de cena que a pessoa conferiu.
- A exclusão pede confirmação, é imediata e não tem volta. Encerra as sessões em todos os aparelhos.
- As conferências de minuto continuam valendo, sem indicar quem as fez.
- Quem entrar de novo depois recebe uma conta nova, como `Member`.

## No site

- `/entrar` diz o que é guardado, leva ao Google e explica quando o login falha. Depois, a pessoa volta à página em que estava. Usa `noindex`.
- O cabeçalho mostra "Entrar" ou o acesso à conta. As páginas públicas não esperam essa informação para aparecer.
- `/conta` mostra os dados, a exportação, a exclusão e o botão de sair. Usa `noindex`.

## Como falha

| Situação | Resposta | `code` |
| --- | --- | --- |
| Sem sessão, sessão vencida ou conta excluída | 401 | `unauthenticated` |
| Papel insuficiente | 403 | `forbidden` |
| Escrita vinda de outro site | 403 | `cross_site_request` |
| Corpo acima do limite | 413 | `payload_too_large` |
| Escritas demais | 429, com `Retry-After` | `rate_limited` |
| Banco fora do ar | 503 | `service_unavailable` |

## Limites

- 60 escritas por minuto por conta.
- Corpo da requisição: 512 KB.

## Testes previstos

| O que provar | Tipo |
| --- | --- |
| Login completo com um provedor falso: conta criada na primeira vez e reaproveitada na segunda | Integração |
| `returnUrl` para outro site, inclusive `//site` e `/\site`, leva ao início | Integração |
| `state`, `nonce` ou assinatura inválidos não abrem sessão | Integração |
| E-mail configurado: vira administrador se verificado e sem outro administrador. Nos demais casos, não | Integração |
| `set-role` vale na requisição seguinte, e recusa e-mail desconhecido ou repetido | Integração |
| Sessão continua válida em outra instância da API com o mesmo banco | Integração |
| Conta excluída: a outra sessão dela recebe 401 | Integração |
| Exportação só traz dados da própria conta | Integração |
| Escrita com `Origin` de outro site ou sem `Origin` é recusada | Integração |
| Limites de frequência e de tamanho | Integração |
| Cada rota da API declara o acesso esperado, e o teste falha se faltar alguma | Integração |
| Entrar, ver a conta, sair e excluir | Navegador |
| Ambiente completo sobe sem credencial do Google | Ambiente completo |

## Fora do escopo

- Outro meio de login.
- Tela para administrar contas e papéis.
- Encerrar as sessões de outros aparelhos sem excluir a conta.
- Limite de requisições por IP, que entra antes da publicação do site.
