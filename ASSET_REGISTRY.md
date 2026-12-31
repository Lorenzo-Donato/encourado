# Registro de assets

| Arquivos | Origem | Dimensões | Licença | Estado |
|---|---|---|---|---|
| `assets/sprites/*.png` e `.json` | PixelLab, lote de 2026-12-26, montados por `tools/build_sheets.py` | células de 72 a 120, 8 direções | Termos do PixelLab | Experimental |
| `assets/tiles/*.png`, menos `cactus` | PixelLab, mesmo lote | ground: 16 tiles de 32 | Termos do PixelLab | Experimental |
| `assets/tiles/cactus.png` | `tools/gen_placeholder_assets.py` | 48 x 72 | Original da Stray Byte | Aprovado no playtest 1 |
| `assets/audio/*.wav` | mesmo script, síntese pura, sem samples | mono 22 kHz | Original | Provisório |
| `assets/audio/hub_bodega_base.ogg` | `tools/gen_music.py`, síntese pura, sem samples | estéreo 44,1 kHz, 96 BPM, 40 s em loop | Original | Em uso, espera ouvido de gente |
| `assets/audio/caatinga_dia_forro_metal.ogg` | idem | 144 BPM, 16 compassos, 26,667 s em loop | Original | Em uso, espera ouvido de gente |
| `assets/audio/caatinga_noite_zumbi_layer.ogg` | idem; toca por cima da faixa do dia | 144 BPM, 16 compassos, 26,667 s em loop | Original | Em uso, espera ouvido de gente |

O laço de percussão usa a célula rítmica do baião, sem citar melodia ou gravação existente. A fonte da interface é a padrão embutida no Godot.

## Pacote da Demo v1, 2026-12-31 (em uso)

Origem: pasta "Encourado - Bilhetes" do Google Drive, produzida por Luiz Flor com o Antigravity. Paleta cordel-16 mais o contorno #180E12. Conferidos com `tools/check_art.py` e o toolkit do Lorenzo: nenhum pixel semitransparente, solto ou fora da paleta.

| Arquivos | Uso |
|---|---|
| `assets/palettes/cordel-16-*.gpl` | Paletas de dia, entardecer e noite |
| `assets/map/tiles`, `bodega`, `props` | Chão, Bodega em duas camadas e peças |
| `assets/items/items_e_vfx_hud` | Ícones dos itens e da moeda |
| `assets/sprites/player/lu_respawn_pedacos`, `lu_spawn_fumaca` | Chegadas no Ponto Riscado |
| `assets/sprites/npcs/compadre_fulo_balanco`, `boneco_treino` | Compadre Fulô e boneco |
| `assets/vfx/vfx_impact_frames_combo` | Quadros de impacto |
| `assets/portraits/*.png` | Seis bustos pintados, 1280x720, fundo transparente |

## PixelLab

### Lote de 2026-12-26 (em uso no jogo)

Custo: 209 gerações, com descartes. Prompts e parâmetros exatos: `assets/pixellab/_src/prompts/`. Originais: `assets/pixellab/_src/raw/`. Remontar: descompactar cada ZIP numa pasta de mesmo nome e rodar `tools/build_sheets.py assets/pixellab/_src/recipes.json PASTA`.

| Asset | ID no PixelLab |
|---|---|
| Encourado P1, Vaqueiro Seco (P1 > P1b > P1c) | `21ae5e80-210b-4fbf-b95f-26593f5d4654` |
| Encourado P2, Couro Vivo | `becfcf11-1c9a-4584-bb11-fe07271f7d6d` |
| Encourado P3, Defunto Costurado (P3 > P3b > P3c) | `4b5f5ac9-4780-4555-8614-36999b7ec940` |
| P1 em 96 px, só comparação de escala | `3cb6b335-a0d6-403b-8c69-4ea958d9efe0` |
| Esfomeado v2 / Ossada v2 | `73ab5e4c-f0b5-4f66-82c3-4e45e50a0dd5` / `1149cb12-448e-46a2-94bb-db2dd16e9f2d` |
| Cuspidor v1 / Cascudo v1 | `21dc2d54-8e42-4029-b7b9-ab65229ed041` / `de7ddfec-9607-4037-bea6-b91f0137ffb4` |
| Chão (tileset) | `77c17fcc-165a-4d06-aae7-fd3306de0b1b` |
| rock / rocks | `73a5b72a-17dc-4352-aed4-133d1ddd5527` / `1ad66c3c-96ac-45cc-8ee0-d0a0119a886e` |
| tree / wall | `040a1461-c92c-4ad0-84a1-baca3d68fa34` / `fac95a96-fe49-4222-b294-c218b28ae79d` |
| bush / ossos | `69135742-37e7-4c23-85c5-b90acafef78d` / `799665c0-8f47-41c9-899a-3ef06d712ee7` |
| seixos / tufo | `268a1367-5257-4938-8bab-b2fbeca1bb20` / `c1ba8729-c310-4ee8-b7b5-d7f0bc5b003e` |

Edição local: recorte, montagem e remoção da areia laranja na base de `rock.png`; cores ajustadas em tempo de execução. Gerados e não usados: dois tilesets, xique-xique, mourão e os estados P1, P1b, P3, P3b.

### Lote caatinga, 2026-12-26 (em uso)

Custo: 150 gerações, com descartes. Prompts: lotes 5 a 7 em `assets/pixellab/_src/prompts/`. As quatro criaturas anteriores estão em `assets/reserva/`.

| Asset | ID no PixelLab |
|---|---|
| Caititu / Tatu-peba | `5c58ae07-15d4-42c8-b0aa-7d669ff8f6d3` / `7ef6cb7f-9456-499d-91d0-911acbbfc615` |
| Boi da Seca / Carcará | `e4b3d2e8-c13d-4a5f-b2cf-0e87b5366ca2` / `e61a822a-8bc6-4fd8-b0df-58cc10f5305b` |
| Xique-xique | `36d7316a-0f50-4a53-8292-dbb0686689da` |
| Fundo da tela inicial (`assets/ui/title_bg.png`) | `df67ff36-945f-4946-847d-7d338f495c64` |
| Casa de taipa / carro de boi | `81e04140-bad1-4be9-a0c1-3a11c3c88194` / `44f21896-228b-4cc3-bba1-ba865dc605e8` |
| Juazeiro / cruz de estrada | `b8433752-0e5e-461b-aba9-db33e2c6c7a3` / `616f6790-4f81-4b63-b095-ac8472dd5128` |
| Macambira / coroa-de-frade | `0e3837f8-b3b8-4743-811e-3a05b781b1d9` / `b279e190-2e7d-4153-909f-6ac763ccd724` |

Cerca de varas: `15d2229f-eb3b-41f1-adf7-63185b041d99`. Letreiro (`assets/ui/logo*.png`): desenho próprio, `tools/gen_logo.py`. Descartados: primeiro xique-xique (simpático demais), casa com cara de pedra, carroça de rodas raiadas.

### Conjunto v1

Conjunto de referência v1 em `assets/pixellab/`, experimental e **ainda não usado pelo jogo**. Prompts, IDs, custos e descartes: [docs/ASSET_REGISTRY.md](docs/ASSET_REGISTRY.md).

Termos lidos em 2026-12-25 (<https://www.pixellab.ai/termsofservice>, versão de 2026-10-30):

- 1.3 e 3.3: o usuário detém os direitos do que cria, com uso comercial permitido.
- 1.2: proibido treinar modelos com as imagens.
- **2.2: uso programático só pela API oficial.** Usamos o servidor MCP oficial; nada de automatizar o site pelo navegador.

Para cada asset, registrar: arquivo, data, ferramenta, prompt, parâmetros, dimensões, versão e edições. Nunca registrar o token.
