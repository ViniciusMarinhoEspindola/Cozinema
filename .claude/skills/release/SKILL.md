---
name: release
description: Prepara uma versão do Cozinema, com número e notas de atualização.
disable-model-invocation: true
---

# Versão

1. Confirme que a `main` está atualizada, sem mudanças locais e com o CI verde. Se não estiver, pare.
2. Liste os commits desde a última tag. Sem tag, use o histórico inteiro.
3. Sugira o número pelo SemVer: `feat` aumenta o segundo, `fix` aumenta o terceiro e mudança incompatível aumenta o primeiro. Antes da 1.0.0, mudança incompatível aumenta o segundo.
4. Escreva as notas em português, para quem usa o site. Conte o que mudou na prática, sem termos técnicos. Mudança interna fica de fora.
5. Mostre o número e as notas e **espere a aprovação**.
6. Crie a tag anotada `vX.Y.Z`. Peça confirmação antes de enviá-la ao GitHub e de publicar a versão.
