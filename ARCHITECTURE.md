# Arquitetura

```
teclado / controle / bot -> InputFrame -> CombatWorld.Step() -> SimEvent[] -> visual, som, HUD
                                               ^
                                   content/**/*.json (validado ao carregar)
```

- **`core/`** é C# puro, sem Godot. Contém todas as regras: movimento, colisão, golpes, IA e ondas. Passo fixo de 1/60 s, determinístico para a mesma semente e entradas.
- **`presentation/`, `systems/`, `chapters/`** usam Godot. Leem o estado e reagem a eventos, mas nunca alteram a simulação. As posições são interpoladas para monitores acima de 60 Hz.
- **`platform/`** transforma dispositivos em `InputFrame`. Toque será mais uma implementação de `IPlayerInput`.
- **`content/`** guarda números, ondas e textos. Referência quebrada falha no carregamento.
- `core/`, `tests/`, `tools/` e `docs/` têm `.gdignore`, para o Godot não importá-los.

## Por que não usar a física do Godot

Círculos contra caixas bastam para este jogo. Em troca, os testes jogam centenas de lutas em segundos e o hitbox não depende da ordem dos nós. **Custo:** colisão com formas complexas ou tilemaps grandes exigirá código próprio (grade espacial). Reavaliar na M3 ou se um capítulo pedir terreno irregular.

## Como estender

- **Golpe ou inimigo novo com comportamento existente:** só JSON e um spritesheet com o mesmo id.
- **Comportamento novo de inimigo:** `EnemyBrain` é uma única máquina de estados. Separar em estratégias quando surgir o segundo comportamento (à distância, M3), não antes.
- **Sede e presença (M2):** módulos em `core/hunger` e `core/presence`. As pastas do briefing nascem junto com o código, não vazias.

## Armadilhas conhecidas

- Propriedades com valor padrão nos registros de dados usam `set`: o gerador do System.Text.Json zera padrões de `init` ausentes no JSON.
- Texturas usadas em `_Draw` precisam ficar em um campo. Se forem locais, o C# as coleta e o desenho sai branco.

## Plataformas

| Alvo | Estado em 2026-12-25 |
|---|---|
| Linux x86_64 | Exporta e o binário exportado roda (smoke test) |
| Windows x86_64 | Exporta; **não executado** |
| Android | Preset criado; exportação **falhou** por faltar Android SDK e keystore |
| iOS | Só a partir de macOS |
| Web | Godot 4 não exporta C# para web |

A documentação do Godot 4.8 ainda chama C# no Android de *experimental*. O risco é moderado porque `core/` não depende da engine. Se o Android falhar, as alternativas são: reescrever só a apresentação em GDScript (o core em C# não serviria, custo alto), adiar o mobile, ou portar o core a outro framework .NET. Validar em aparelho real **antes da M4**.
