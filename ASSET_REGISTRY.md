# Registro de assets

| Arquivos | Origem | Dimensões | Licença | Estado |
|---|---|---|---|---|
| `assets/sprites/{encourado,esfomeado,ossada}.png` | `tools/gen_placeholder_assets.py` | 288 x 144 (6 x 3 quadros de 48) | Original da Stray Byte | Provisório |
| `assets/tiles/{ground,rock,cactus}.png` | mesmo script | 192 x 32, 72 x 56, 48 x 72 | Original | Provisório |
| `assets/audio/*.wav` | mesmo script, síntese pura, sem samples | mono 22 kHz | Original | Provisório |

O laço de percussão usa a célula rítmica do baião, sem citar melodia ou gravação existente. A fonte da interface é a padrão embutida no Godot.

## PixelLab

Conjunto de referência v1 em `assets/pixellab/`, experimental e **ainda não usado pelo jogo**. Prompts, IDs, custos e descartes: [docs/ASSET_REGISTRY.md](docs/ASSET_REGISTRY.md).

Termos lidos em 2026-12-25 (<https://www.pixellab.ai/termsofservice>, versão de 2026-10-30):

- 1.3 e 3.3: o usuário detém os direitos do que cria, com uso comercial permitido.
- 1.2: proibido treinar modelos com as imagens.
- **2.2: uso programático só pela API oficial.** Usamos o servidor MCP oficial; nada de automatizar o site pelo navegador.

Para cada asset, registrar: arquivo, data, ferramenta, prompt, parâmetros, dimensões, versão e edições. Nunca registrar o token.
