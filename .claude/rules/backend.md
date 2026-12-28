---
paths:
  - "src/**"
  - "tests/**"
---

# Backend

- Um handler por caso de uso. Pedido, validação e resposta ficam na mesma pasta, organizada por funcionalidade.
- Endpoint não decide nada: converte a requisição para o handler e o resultado para HTTP.
- Regra de negócio fica no Domain. Entidade não expõe `set` público.
- Falha esperada é um resultado. Exceção é para o inesperado.
- `CancellationToken` em toda operação assíncrona. Se uma biblioteca puder ignorá-lo, imponha o limite, como em `DatabaseHealthCheck`.
- Não crie interface para uma classe única. Ela se justifica em serviço externo ou quando já há duas implementações.
- Rota que não é para qualquer conta usa `RequireCapability`. Nunca cite um papel na rota.
- Toda rota entra na tabela de acesso de `LoginByDefaultTests`.
- Rota pública exige `AllowAnonymous` explícito e um teste.
- Mudou endpoint ou DTO: rode `./scripts/generate-api.sh`. Declare os erros possíveis com `ProducesProblems`.
- Pacote novo: versão em `Directory.Packages.props` e arquivo de trava atualizado com `dotnet restore`.
- Nomes de teste descrevem o comportamento: `Ready_returns_200_when_database_responds`.
