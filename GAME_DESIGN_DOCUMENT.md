# Game Design Document

Fonte da visão: o briefing dos criadores. Aqui ficam o resumo e o que já foi implementado.

**Pilares (aprovados):** combate visceral e responsivo; progressão não linear; identidade nordestina; do massacre à estratégia; arquitetura expansível. Diversão antes de complexidade.

## Combate implementado (experimental)

- **Combo:** leve, leve, leve arremessa. Leve, leve, pesado é um giro de 360°. Há 16 ticks de tolerância para continuar o combo.
- **Pesado:** lento e comprometido (não dá para esquivar durante a preparação), mas interrompe qualquer inimigo.
- **Esquiva x investida:** a esquiva é curta e protege. A investida é longa, empurra e abre golpes próprios, mas não protege.
- **Arremesso:** inimigos lançados derrubam outros, inclusive depois de mortos, e sofrem dano na cerca e nas pedras. Posicionar a horda vira tática.
- **Buffer** de 10 ticks, que não envelhece durante o hitstop. O hitstop é por ator: só atacante e atingido congelam.
- **Assistência de mira** de 40°, útil para controle e, no futuro, toque.
- **Justiça:** todo ataque inimigo mostra a área real no chão, trava a direção na metade do aviso, e poucos inimigos atacam ao mesmo tempo.
- **Morte:** volta à mesma onda com um botão, após meio segundo.

| Inimigo (nome provisório) | Papel |
|---|---|
| Esfomeado | Massa da horda. Fraco, cai com um combo leve |
| Ossada | Carcaça de boi. Ignora golpes leves, exige arremesso, pesado ou esquiva |

## Em aberto

- Quanto a sede deve punir. Risco: virar uma barra de fome comum.
- Se a cura entre ondas some quando "devorar" existir (proposta: sim).
- Arma do Encourado: hoje o golpe é um rastro abstrato (garras, facão, ferrão de vaqueiro?).
