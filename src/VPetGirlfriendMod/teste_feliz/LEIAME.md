# Teste: animação "parada feliz" (Default / Happy)

Origem: `mod/0000_core/pet/vup/Default/Happy` (pet padrão do VPet).
O jogo sorteia entre 3 variações (pastas `1`, `2`, `3`), cada uma com 13 frames (1,875 s).
Somando as três são 39 frames, mas só **18 desenhos únicos**.

## O que fazer

1. Redesenhe as imagens de `referencia/` como a sua personagem.
2. Salve em `redesenhado/` com **o mesmo nome**.

Para o primeiro teste bastam **01 a 09** (variação 1 completa). 10–11 completam a variação 2 e 12–18 a variação 3.

## Regras para o teste funcionar

- **1000×1000 px**, PNG com **fundo transparente**.
- Mesma **posição e tamanho** da personagem dentro do quadro (pés e cabeça nos mesmos lugares da referência).
- Mesma pose de cada referência; rosto, cabelo e roupa iguais entre os desenhos.

## Sequência (duração → desenho)

| Frame | Duração | Variação 1 | Variação 2 | Variação 3 |
|---|---|---|---|---|
| 1 | 125 ms | 01 | 01 | 01 |
| 2 | 125 ms | 02 | 02 | 02 |
| 3 | 125 ms | 03 | 10 | 12 |
| 4 | 125 ms | 04 | 11 | 13 |
| 5 | 125 ms | 02 | 02 | 14 |
| 6 | 250 ms | 01 | 01 | 15 |
| 7 | 125 ms | 05 | 05 | 16 |
| 8 | 125 ms | 06 | 06 | 17 |
| 9 | 125 ms | 07 | 07 | 18 |
| 10 | 125 ms | 08 | 08 | 08 |
| 11 | 125 ms | 09 | 09 | 09 |
| 12 | 125 ms | 05 | 05 | 05 |
| 13 | 250 ms | 01 | 01 | 01 |
