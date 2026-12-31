# Arquitetura

```
teclado / controle / bot -> InputFrame -> CombatWorld.Step() -> SimEvent[] -> visual, som, HUD
                                               ^
                                   content/**/*.json (validado ao carregar)
```

- **`core/`** é C# puro, sem Godot. Contém todas as regras: movimento, colisão, golpes, IA e ondas. Passo fixo de 1/60 s, determinístico para a mesma semente e entradas.
- **`presentation/`, `systems/`, `chapters/`** usam Godot. Leem o estado e reagem a eventos, mas nunca alteram a simulação. As posições são interpoladas para monitores acima de 60 Hz.
- **`platform/`** transforma dispositivos em `InputFrame`. Toque (`TouchInput`) repassa a leitura ao `DesktopInput` quando não há dedo na tela, então controle físico também funciona no celular.
- **`content/`** guarda números, ondas e textos. Referência quebrada falha no carregamento.
- `core/`, `tests/`, `tools/` e `docs/` têm `.gdignore`, para o Godot não importá-los.

## Demo v1

`DemoSession` (`core/demo/`) envolve o `CombatWorld`: treino, missão, melhorias, relógio, bandos, morte e teleporte. As regras da demo só ligam quando o JSON de combate tem a chave `demo`; a arena usa o mesmo motor sem elas. `DemoRegiao` (`scripts/World/`) liga entrada, sessão e cenas. Conversa e balcão pausam a árvore. Dados em `data/tuning/` e `data/world/`; F8 relê os quatro arquivos sem reiniciar, e arquivo com erro não troca nada. O mapa nasce de `tools/build_region.py`.

Camadas: mundo 0, troca de paleta 1, quadro de impacto 2, interface 3, toque, conversa e balcão 4, pausa 5.

## Por que não usar a física do Godot

Círculos contra caixas bastam para este jogo. Em troca, os testes jogam centenas de lutas em segundos e o hitbox não depende da ordem dos nós. **Custo:** colisão com formas complexas ou tilemaps grandes exigirá código próprio (grade espacial). Reavaliar na M3 ou se um capítulo pedir terreno irregular.

## Como estender

- **Golpe ou inimigo novo com comportamento existente:** só JSON e um spritesheet com o mesmo id.
- **Comportamento novo de inimigo:** `EnemyBrain` é uma única máquina de estados, com distância e guarda ligadas por dados. Separar em estratégias quando entrar a percepção (M4).
- **Fôlego, sangue e sede** vivem em `Player`; projéteis, cobertura e contorno, em `CombatWorld`. Presença e percepção nascerão em módulo próprio.
- **Antes do menu e dos saves:** separar de `Sandbox` a sessão de jogo (progresso, reinício) da cena.

## Armadilhas conhecidas

- Propriedades com valor padrão nos registros de dados usam `set`: o gerador do System.Text.Json zera padrões de `init` ausentes no JSON.
- Texturas usadas em `_Draw` precisam ficar em um campo. Se forem locais, o C# as coleta e o desenho sai branco.

## Plataformas

| Alvo | Estado em 2026-12-25 |
|---|---|
| Linux x86_64 | Exporta e o binário exportado roda (smoke test) |
| Windows x86_64 | Exporta; **não executado** |
| Android | Exporta (arm64, 2026-12-29); **não executado em aparelho** |
| iOS | Só a partir de macOS |
| Web | Godot 4 não exporta C# para web |

A documentação do Godot 4.8 ainda chama C# no Android de *experimental*. O risco é moderado porque `core/` não depende da engine. Se o Android falhar, as alternativas são: reescrever só a apresentação em GDScript (o core em C# não serviria, custo alto), adiar o mobile, ou portar o core a outro framework .NET. Validar em aparelho real **antes da M4**.
