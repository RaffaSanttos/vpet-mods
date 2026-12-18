# Teste: animação "parada" (Default / Nomal / 1)

Origem: `mod/0000_core/pet/vup/Default/Nomal/1` (pet padrão do VPet).

## O que fazer

1. Redesenhe cada imagem de `referencia/` como a sua personagem.
2. Salve em `redesenhado/` com **o mesmo nome** (`01.png` … `06.png`).

## Regras para o teste funcionar

- **1000×1000 px**, PNG com **fundo transparente**.
- Mesma **posição e tamanho** da personagem dentro do quadro (pés e cabeça nos mesmos lugares da referência).
- Mesma pose de cada referência; rosto, cabelo e roupa iguais entre os 6 desenhos.

## Sequência da animação (8 frames, 1,5 s, em loop)

| Ordem | Duração | Desenho |
|---|---|---|
| 1 | 250 ms | 01 |
| 2 | 125 ms | 02 |
| 3 | 125 ms | 03 |
| 4 | 375 ms | 04 |
| 5 | 125 ms | 05 |
| 6 | 250 ms | 06 |
| 7 | 125 ms | 02 |
| 8 | 125 ms | 01 |

São 8 frames, mas só 6 desenhos: o 01 e o 02 se repetem.
