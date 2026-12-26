# Balanceamento

Fonte dos números: `content/combat/combat.json` e `content/encounters/sandbox.json`. F8 recarrega com o jogo aberto.

## Curva medida por bots (24 lutas cada, limite de 5 minutos, 2026-12-25)

| Bot | Ondas vencidas (média, mín. a máx.) | Abates | Dano por minuto |
|---|---|---|---|
| Nunca esquiva | 7,6 (1 a 11) | 227 | 109 |
| Esquiva 50% | 9,7 (1 a 15) | 363 | 75 |
| Esquiva 90% | 12,3 (1 a 16) | 538 | 60 |

Leitura: esmagar botões funciona no começo, como pede o *early game*, e esquivar compensa. O limite de 5 minutos achata o melhor bot. Bots reagem com precisão e miram perfeitamente, então pessoas devem ir pior.

O teste `Difficulty_welcomes_mashers_and_rewards_dodging` falha se essa ordem se inverter ou se o bot que nunca esquiva vencer menos de 1,5 onda em média.

## Pontos de partida

- Esfomeado: 30 de vida, cai em leve, leve, leve. Aviso de 27 ticks (0,45 s).
- Ossada: 110 de vida, ignora golpes leves. Aviso de 44 ticks (0,73 s).
- Leve sai em 4 ticks; pesado, em 15.
- Esquiva: 13 de 18 ticks invulneráveis. Investida: recarga de 45 ticks.
- Após a lista, cada onda cresce 20%.
