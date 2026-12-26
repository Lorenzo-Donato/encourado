# ENCOURADO: A Sede e o Santo

Beat 'em up top-down de horror folclórico nordestino. Stray Byte (Lorenzo Donato e Luiz).

**Estado:** Milestone 1, arena de combate jogável. Arte e som provisórios.

## Requisitos

- .NET SDK 10 ou mais novo (testado com 11.0.101)
- Godot **4.8 .NET** (a edição comum não roda C#). `./godot.sh` procura em `~/.local/opt/godot-mono-4.8`; para outro local, defina `GODOT=/caminho/do/godot`.

## Jogar

```bash
dotnet build Encourado.csproj
./godot.sh --headless --path . --import   # só na primeira vez ou após mudar assets
./godot.sh --path .
```

| Ação | Teclado e mouse | Controle |
|---|---|---|
| Mover / mirar | WASD ou setas / mouse | Analógicos |
| Golpe leve / pesado | Botão esquerdo ou J / botão direito ou K | X / Y |
| Esquiva (invulnerável) | Espaço | A |
| Investida (empurra, sem invulnerabilidade) | Shift | B ou RB |
| Recomeçar a onda / pausar | R / Esc | Start pausa |

Experimente: leve, leve, **pesado** (giro); investida + leve ou pesado; arremessar inimigos na cerca e uns nos outros.

Depuração: F1 caixas, F2 estatísticas, F3 câmera lenta, F4 quadro a quadro (F5 sai), F5 invencível, F6/F7 cria inimigos, F8 recarrega o JSON de balanceamento, F9 mata todos.

## Testar e exportar

```bash
dotnet test tests
./godot.sh --headless --path . -- --input-check                    # teclas e cliques reais
./godot.sh --headless --fixed-fps 60 --path . -- --smoke=5000 --seed=4  # bot joga
./godot.sh --path . -- --bot --wave=5                              # assistir ao bot
mkdir -p build/linux && ./godot.sh --headless --path . --export-release Linux build/linux/encourado.x86_64
```

Documentos: [ROADMAP](ROADMAP.md), [GDD](GAME_DESIGN_DOCUMENT.md), [arquitetura](ARCHITECTURE.md), [arte](ART_BIBLE.md), [lore](LORE_BIBLE.md), [assets](ASSET_REGISTRY.md), [balanceamento](BALANCING.md), [playtest](PLAYTEST.md), [decisões](DECISIONS.md), [problemas](KNOWN_ISSUES.md), [mudanças](CHANGELOG.md), [regras para agentes](AGENTS.md).
