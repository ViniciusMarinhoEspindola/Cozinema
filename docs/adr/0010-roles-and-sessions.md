# 0010: Papéis no banco e sessão conferida a cada requisição

- **Status:** aceita, ainda não implementada
- **Data:** 2026-12-27

## Contexto

O [ADR 0005](0005-google-login.md) define o login e o cookie, mas não quem administra o catálogo, como esse acesso é retirado nem onde ficam as chaves que protegem o cookie. Por padrão, um contêiner novo cria chaves novas e desconecta todos.

## Decisão

### Papéis

- O papel é uma coluna da conta, com valores fechados: `Member` e `Administrator`.
- As rotas exigem uma permissão, como "cuidar do catálogo", e um só lugar no código diz quais papéis a têm. Nenhuma rota cita um papel.
- O primeiro administrador é definido por configuração e só é promovido quando não existe nenhum. Depois, o papel muda pelo comando `set-role`, que roda com o usuário restrito do banco.

### Sessão

- O cookie guarda só o id da conta. A cada requisição com login, a API lê no banco se a conta existe e qual é o papel dela.
- As chaves ficam no PostgreSQL, com `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`.

## Consequências

- Retirar um papel ou excluir uma conta vale na requisição seguinte.
- Um papel novo é um valor a mais e uma linha no mapa de permissões, sem mudar as rotas.
- Cada requisição com login custa uma consulta pela chave primária.
- Trocar o contêiner ou rodar mais de uma instância não derruba as sessões.
- Quem lê o banco inteiro alcança também as chaves e poderia forjar uma sessão. Cifrá-las com uma chave de fora do banco é exigido antes da publicação.
- Sair apaga o cookie daquele navegador. Uma cópia roubada antes disso vale até vencer.
- Se não restar nenhum administrador, o e-mail configurado volta a ser promovido no próximo login. Serve de recuperação, e por isso a configuração deve apontar para uma conta ativa.

## Alternativas

- **Lista de administradores só na configuração:** dispensaria a coluna e o comando, mas cada mudança exigiria reiniciar a API, e um papel novo exigiria outra lista.
- **Papel dentro do cookie:** evitaria a consulta, mas a retirada só valeria no próximo login.
- **Sessão guardada no banco:** permitiria encerrar cada uma, com mais uma tabela e limpeza periódica. Pode ser adotada se surgir a necessidade.
- **Chaves em um volume:** dispensaria o pacote, mas prenderia a API a um disco compartilhado.
