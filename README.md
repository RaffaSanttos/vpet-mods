# Mods do VPet-Simulator (Rafael)

Mods próprios para o [VPet-Simulator](https://store.steampowered.com/app/1920960/) (Steam, App ID 1920960).
A pasta do repositório é a própria instalação do jogo (`steamapps/common/VPet`); o `.gitignore` deixa entrar
só o que é nosso.

| Pasta | O que é |
|---|---|
| `src/VPetGeminiCompanion/` + `mod/VPetGeminiCompanion/` | **ADA** — companheira com IA (Google Gemini): conversa, reage ao jogo e ao PC, memória, tarefas/lembretes, cuidados (água/alongamento) e ferramentas no computador. Documentação completa no [`CLAUDE.md`](CLAUDE.md); melhorias em [`MELHORIAS.md`](mod/VPetGeminiCompanion/MELHORIAS.md). |
| `src/VPet-Simulator.*` + `mod/VPetBaseOptimizer/` | Motor do VPet com otimizações (GC, cache de frames, balão sem atraso) e o pacote que aplica/restaura os DLLs. |
| `src/VPetGirlfriendMod/` + `mod/VPetGirlfriendMod/` | Avatar em camadas com guarda-roupa dinâmico. |

## Build da ADA

```
cd src/VPetGeminiCompanion
dotnet build -c Release
```

A saída vai direto para `mod/VPetGeminiCompanion/plugin/` (fechar o VPet antes: ele trava a DLL).
As referências apontam para os DLLs do jogo na raiz da instalação.

## Fora do repositório (de propósito)

`config.json` (chave da API, cifrada com DPAPI), memórias, histórico de conversa, `ada/` (tarefas e lembretes
pessoais), logs e uso de cota. Num PC novo, a chave é inserida de novo nas configurações do mod.
