# Bíblia de arte

Direção aprovada: **gótico de cordel**. Couro, xilogravura, terra, carmesim e sombra funda.

## Parâmetros técnicos (propostos, em teste no jogo)

| Item | Valor |
|---|---|
| Resolução interna | 640 x 360, ampliada; filtro nearest |
| Tile | 32 x 32 |
| Personagem | gerado em 64 px (proposta); célula, pés e altura no `.json` de cada folha |
| Altura | Encourado cerca de 61 px; esfomeado 52; ossada 87 |
| Perspectiva | top-down alta de 3/4 |
| Luz | de cima, à esquerda |
| Contorno | 1 px, `#180E12` |
| Planilha | linhas: S, SE, E, NE, N, NW, W, SW; colunas: parado, andar (8), leve (8), pesado (8, só jogador) |

## Paleta de trabalho

Tinta `#180E12`, couro `#8E4E2A` / `#5E3020` / `#BC743E`, sangue `#961622`, brasa `#FF4A30`, osso `#D4C4A0`, cinza `#7C6A68`, terra `#B89670`, mandacaru `#4A683E`.

**Contraste antes de clima:** o primeiro chão, marrom escuro, escondia o Encourado. Por isso a terra é clara e o personagem, escuro.

Vermelho translúcido no chão é reservado para perigo.

## O Encourado

Copa redonda e aba curta de couro, gibão, peitoral, perneiras, luvas e olhos em brasa. Nada de Zorro, capa de vampiro ou aristocrata europeu. Nenhuma sprite atual é definitiva.

Três propostas em jogo (F10), lado a lado em `docs/arte/propostas_encourado.png`:

1. **Vaqueiro Seco:** couro ruivo com costura creme, pele de carvão. A roupa mais legível na horda.
2. **Couro Vivo:** chifres e couro cru preto e creme. Silhueta mais demoníaca, porém escura.
3. **Defunto Costurado:** couro negro, cara de caveira, olhos vermelhos. A mais sinistra.

Recomendação técnica: a 1, por leitura. A escolha é dos criadores.

## Antes de produzir em volume no PixelLab

1. ~~Gerar um conjunto mínimo.~~ Feito em `assets/pixellab/`, com 8 direções e células de 80 x 80 (os provisórios usam 3 e 48).
2. ~~Colocar no jogo e comparar em movimento e em horda.~~ Feito com o lote de 2026-12-26.
3. Aprovação de Lorenzo e Luiz.
4. Só então ampliar, registrando tudo em ASSET_REGISTRY.md.
