# Registro de assets

## PixelLab: conjunto de referência v1 (2026-12-25)

- **Situação:** experimental. Nada aqui é a aparência definitiva do Encourado.
- **Origem:** servidor MCP oficial do PixelLab, conta de um dos criadores.
- **Licença:** termos do PixelLab de 2026-10-30. Uso comercial permitido e direitos do criador (1.3, 3.3); uso programático só pela API oficial (2.2); proibido treinar modelos com as saídas (1.2). Também se aplica a Open RAIL-M (4.1).
- **Custo total:** 52 gerações, incluindo descartes.
- **Parâmetros:** vista `low top-down`, personagem em tela de 48x48, tiles de 32x32, contorno preto, viewport 640x360.

| Arquivo em `assets/pixellab/` | Conteúdo | ID no PixelLab |
|---|---|---|
| `encourado.png` | 8 direções x 13 colunas: parado, caminhada (6), golpe leve (6). Células 80x80 | `737b4c9b-b23e-487b-8397-18ec1ec93d5e` |
| `esfomeado.png` | 8 direções, só parado. Células 80x80 | `c6c52d50-6d46-4751-a85b-31a7ecf3e716` |
| `tileset_sertao_32.png` e `.json` | 16 tiles Wang (cantos), terra rachada e capim seco | `bf8e3bcd-8cac-4727-8652-1973a878ff39` |
| `sheets.json` | Colunas, linhas e pivô das folhas | gerado localmente |

Quadros crus em `_src/`. Para remontar as folhas: `python3 assets/pixellab/_src/build_sheets.py` (requer ImageMagick).

### Prompts

**Encourado (v3, 48 px):** Thin sinister demon with charcoal black skin and glowing red eyes, dressed head to toe in worn dark russet leather. Small round dome leather helmet-hat with a very narrow brim, like a leather pith cap, chin strap. Snug hip-length leather tunic with long sleeves and a stiff leather bib breastplate held by crossed straps, cream stitched spiral patterns. Tight leather leg guards covering the whole leg down to leather sandals. Black clawed hands hanging open. Slightly hunched predator stance.

**Caminhada (skeleton-v3):** clipe `walking`, 8 direções.

**Golpe S, SE, E (v3, 6 quadros, `claw_light_clean`):** lunging forward one step and swinging the right clawed hand across in front of the chest, arm fully extended at the peak, body twisting with the blow, then returning to stance. Clean solid limbs, only the body moves

**Golpe N, NE (v3, 6 quadros, `claw_light_back`):** seen from behind, facing away from the viewer the whole time: lunges away from the viewer and thrusts the right clawed hand upward and forward past the hat, arm fully extended, back always visible, then returns to stance

**Esfomeado (v3, 48 px):** Starving drought ghoul, a fictional monster with an emaciated humanoid body, pale ashen grey cracked skin like dried mud, visible ribs, sunken black eye sockets with faint bone-yellow glints, wide hungry jaw, long thin arms with claws, a ragged colourless loincloth. Hunched and lurching forward. Pale ash and bone colours, dark ink shadows, easy to read silhouette.

**Tileset (standard, `enhance=false`, flat shading, low detail):** inferior: dry packed pale greyish-beige dusty earth, desaturated, very faint thin hairline cracks, low contrast, calm quiet surface. Superior: sparse dead grass on pale grey-olive sandy soil, desaturated, few small tufts, low contrast

### Edições locais

- Golpe em W, SW e NW: espelho horizontal de E, SE e NE.
- Remoção de pixels soltos fora da silhueta.
- Quadros de 48, 68 e 80 px centralizados em células de 80 px, sem redimensionar.

### Descartados

| ID | Motivo |
|---|---|
| `d18941c1-7a6c-4c7c-a6bc-9cd583f769c0`, `72503ed1-dbd4-4a65-bde5-af740eefa619`, `95e6d4ad-0f75-4d99-a9b3-c65e9c905181` | Leitura de caubói texano: Stetson e jeans |
| `8882b5f0-6bd1-4393-957a-532760bcf884` | Chapéu correto, mas gibão virou sobretudo com capa |
| `fc13dc99-bab1-47d2-a82e-478ef2220db3` | Boné e uniforme genérico |
| tileset `06543221-7d9a-4b66-acc6-5be5a111fea0` | Laranja saturado, confunde com o couro |

### Lições de prompt

- Evitar "cowboy" e "vaqueiro": puxam para o faroeste. Descrever a peça (copa redonda, aba curta).
- Pedir "only the body moves" reduz os riscos de efeito nos golpes, mas não os elimina; conferir os quadros.
- Validar o golpe em todas as direções: algumas giram o corpo no meio.

### Pendências

- Gola larga e chapéu ainda lembram capacete; comparar com fotos de gibões e chapéus reais.
- Pés oscilam até 4 px entre quadros (linhas 59 a 63 da célula).
- Grama do tileset repete visivelmente em áreas grandes.
- Esfomeado sem animações.
