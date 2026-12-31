# ENCOURADO: A Sede e o Santo

Beat 'em up top-down de horror folclórico nordestino. Stray Byte (Lorenzo Donato e Luiz).

**Estado:** Demo v1 jogável, com sprites de combate ainda provisórios.

## Requisitos

- .NET SDK 10 ou mais novo (testado com 11.0.101)
- Godot **4.8 .NET** (a edição comum não roda C#). `./godot.sh` procura em `~/.local/opt/godot-mono-4.8`; para outro local, defina `GODOT=/caminho/do/godot`.

## Jogar

```bash
dotnet build Encourado.csproj
./godot.sh --headless --path . --import   # só na primeira vez ou após mudar assets
./godot.sh --path .
```

No celular, os controles aparecem na tela. Para ver o mesmo no computador: `./godot.sh --path . -- --touch`.

### Demo v1

| Ação | Teclado e mouse | Controle |
|---|---|---|
| Mover / passo leve | WASD / Alt ou Ctrl | Analógico (pouca inclinação é passo leve) |
| Peixeira / facão / chicote | J ou botão esquerdo / K ou botão direito / L | X / Y / B |
| Esquiva / investida | Espaço / segurar Espaço | A / segurar A |
| Aparar | Q ou Shift | RB |
| Conversar e executar | E ou F | LB |
| Cachaça, fogo, fumo (segurar), pemba | 1, 2, 3, 4 | Direcional |

Depuração: F1 caixas, F2 números, F3 lento, F4 quadro a quadro, F5 invencível, F6 +3 h, F7 +50 moedas, F8 recarrega os JSON, F9 mata os bichos, F10 visual, F11 pula o treino.

### Arena de teste

| Ação | Teclado e mouse | Controle |
|---|---|---|
| Mover / mirar | WASD ou setas / mouse | Analógicos |
| Golpe leve / pesado | Botão esquerdo ou J / botão direito ou K | X / Y |
| Esquiva (invulnerável) | Espaço | A |
| Investida (empurra, sem invulnerabilidade) | Shift | B ou RB |
| Devorar inimigo marcado com gota | E | LB |
| Trocar proposta visual do Encourado | F10 | |
| Recomeçar a onda / pausar | R / Esc | Start pausa |

Experimente: leve, leve, **pesado** (giro); investida + leve ou pesado; arremessar inimigos na cerca e uns nos outros.

Depuração (só em desenvolvimento ou com `-- --dev`): F1 caixas, F2 estatísticas, F3 câmera lenta, F4 quadro a quadro (F5 sai), F5 invencível, F6/F7 cria inimigos, F8 recarrega o JSON de balanceamento, F9 mata todos, F11/F12/Insert cria xique-xique/tatu/carcará.

## Testar e exportar

```bash
dotnet test tests
./godot.sh --headless --path . -- --input-check                    # teclas, cliques e pausa
./godot.sh --headless --path . -- --touch-check                    # alavanca, botões, pausa e voltar do Android
./godot.sh --headless --path . -- --menu-check                     # tela inicial pelo controle
./godot.sh --headless --fixed-fps 60 --path . -- --smoke=5000 --seed=4  # bot joga
./godot.sh --path . -- --bot --wave=5                              # assistir ao bot
./godot.sh --headless --path . -- --demo-check                     # demo: teclas, conversa, balcão, relógio, teleporte
./godot.sh --headless --path . -- --demo-touch-check               # o mesmo com toque
./godot.sh --headless --fixed-fps 60 --path . -- --demo-smoke=12000 --seed=3
./godot.sh --path . -- --demo-tour=/tmp/capturas                   # capturas das telas
xvfb-run -a ./godot.sh --path . --write-movie /tmp/filme.avi --fixed-fps 30 -- --demo-film   # vídeo de apresentação
mkdir -p build/linux && ./godot.sh --headless --path . --export-release Linux build/linux/encourado.x86_64
```

Android: configure no editor o SDK do Android e o Java 17 ou mais novo, defina `GODOT_ANDROID_KEYSTORE_RELEASE_PATH`, `_USER` e `_PASSWORD` e exporte com `--export-release Android build/android/encourado.apk`. Só arm64. Atualizar um jogo já instalado exige a mesma chave.

Documentos: [ROADMAP](ROADMAP.md), [GDD](GAME_DESIGN_DOCUMENT.md), [arquitetura](ARCHITECTURE.md), [arte](ART_BIBLE.md), [lore](LORE_BIBLE.md), [assets](ASSET_REGISTRY.md), [balanceamento](BALANCING.md), [playtest](PLAYTEST.md), [decisões](DECISIONS.md), [problemas](KNOWN_ISSUES.md), [mudanças](CHANGELOG.md), [regras para agentes](AGENTS.md).

## Trilha

`pip install -r tools/music/requirements.txt` (e ffmpeg no PATH), depois `python3 tools/gen_music.py`. Para experimentar sem mexer no jogo: `python3 tools/gen_music.py --only dia --out /tmp/x --set distorcao=1.4 --set dia.sanfona=3`. `--stems` grava cada instrumento separado e `--check` confere loop, volume e graves.

Mapa para gravar o violão da Bodega, 96 BPM, 16 compassos de 4/4 (40 s): D5 D5 C D5 | D5 Em C D5 | Bb Bb C D5 | Gm Eb A5 D5.
