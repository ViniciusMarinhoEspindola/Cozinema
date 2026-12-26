---
paths:
  - "web/**"
---

# Frontend

- Leia também `web/AGENTS.md`: a versão do Next.js tem mudanças em relação às anteriores.
- Comece com Server Component. Use `"use client"` no menor componente que precisa de interação.
- Organize por funcionalidade. Uma funcionalidade não importa arquivos internos de outra.
- Sem `any` e sem `dangerouslySetInnerHTML`. O lint recusa os dois.
- Tela que busca dados mostra o que acontece enquanto carrega, quando não há resultado e quando falha.
- Siga a WCAG 2.2 no nível AA. Confira o uso só com teclado, o foco, o contraste e o tamanho dos alvos de toque.
- Os tipos da API vêm de `web/lib/api/schema.d.ts`, que é gerado. Não os escreva nem edite à mão.
- Pense primeiro na tela do celular.
- Dependência nova: versão exata, sem `^`.
