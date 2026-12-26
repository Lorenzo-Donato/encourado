# Bíblia de arte

Direção aprovada: **gótico de cordel**. Couro, xilogravura, terra, carmesim e sombra funda.

## Parâmetros técnicos (propostos, em teste no jogo)

| Item | Valor |
|---|---|
| Resolução interna | 640 x 360, ampliada; filtro nearest |
| Tile | 32 x 32 |
| Quadro de personagem | 48 x 48, pés em (24, 43) |
| Altura | humanoide cerca de 38 px; pequenos 32 px; grandes até 48 px |
| Perspectiva | top-down alta de 3/4 |
| Luz | de cima, à esquerda |
| Contorno | 1 px, `#180E12` |
| Planilha | colunas: parado, passo A, passo B, preparação, golpe, ferido; linhas: baixo, direita, cima (esquerda é espelhada) |

## Paleta de trabalho

Tinta `#180E12`, couro `#8E4E2A` / `#5E3020` / `#BC743E`, sangue `#961622`, brasa `#FF4A30`, osso `#D4C4A0`, cinza `#7C6A68`, terra `#B89670`, mandacaru `#4A683E`.

**Contraste antes de clima:** o primeiro chão, marrom escuro, escondia o Encourado. Por isso a terra é clara e o personagem, escuro.

Vermelho translúcido no chão é reservado para perigo.

## O Encourado

Copa redonda e aba curta de couro, gibão, peitoral, perneiras, luvas e olhos em brasa. Nada de Zorro, capa de vampiro ou aristocrata europeu. A sprite atual **não é definitiva**, e o traje precisa ser conferido com fotografias e acervos de vaqueiros reais.

## Antes de produzir em volume no PixelLab

1. ~~Gerar um conjunto mínimo.~~ Feito em `assets/pixellab/`, com 8 direções e células de 80 x 80 (os provisórios usam 3 e 48).
2. Colocar no jogo e comparar com os provisórios em movimento e em horda.
3. Aprovação de Lorenzo e Luiz.
4. Só então ampliar, registrando tudo em ASSET_REGISTRY.md.
