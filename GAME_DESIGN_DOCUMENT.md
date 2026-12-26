# Game Design Document

Fonte da visão: o briefing dos criadores. Aqui ficam o resumo e o que já foi implementado.

**Pilares (aprovados):** combate visceral e responsivo; progressão não linear; identidade nordestina; do massacre à estratégia; arquitetura expansível. Diversão antes de complexidade.

## Combate implementado (experimental)

- **Combo:** leve, leve, leve arremessa. Leve, leve, pesado é um giro de 360°. Há 16 ticks de tolerância para continuar o combo.
- **Pesado:** lento e comprometido (não dá para esquivar durante a preparação), quebra guarda e interrompe qualquer inimigo. Custa fôlego e perde força a cada alvo.
- **Fôlego:** leves devolvem, pesados e movimentos gastam. Sem fôlego a esquiva sai, mas protege menos.
- **Sangue reclamável:** parte do dano fica listrada na barra e volta ao acertar golpes, antes de escoar.
- **Sede:** saciado, sedento e frenesi mudam dano, recuperação e fôlego. Devorar um inimigo fraco (gota) cura e baixa a sede, com risco.
- **Cobertura:** pedras, muros e árvores param tiros e golpes; arbustos não. Bater no projétil também o desfaz.
- **Esquiva x investida:** a esquiva é curta e protege. A investida é longa, empurra e abre golpes próprios, mas não protege.
- **Arremesso:** inimigos lançados derrubam outros, inclusive depois de mortos, e sofrem dano na cerca e nas pedras. Posicionar a horda vira tática.
- **Buffer** de 10 ticks, que não envelhece durante o hitstop. O hitstop é por ator: só atacante e atingido congelam.
- **Assistência de mira** de 40°, útil para controle e, no futuro, toque.
- **Justiça:** todo ataque inimigo mostra a área real no chão, trava a direção na metade do aviso, e poucos inimigos atacam ao mesmo tempo.
- **Morte:** volta à mesma onda com um botão, após meio segundo.

| Criatura | Base real | Papel |
|---|---|---|
| Caititu | porco-do-mato que vive em bando coeso | Massa da horda; investe com as presas |
| Carcará | ave de rapina do sertão | Voa sobre obstáculos e mergulha de longe. Muros param o mergulho; atingido, cai |
| Xique-xique | cacto da caatinga | Atira espinhos e mantém distância. Pede cobertura. Solta seiva, não sangue |
| Tatu-peba | tatu comum na caatinga | Casco bloqueia golpes de frente. Pede pesado ou flanco |
| Boi da Seca | gado curraleiro, o pé-duro | Bruto. Ignora leves e giro, aviso longo, golpe forte |

Cada criatura é apresentada em uma linha na primeira vez que aparece. As antigas estão em `assets/reserva/`.

## Em aberto

- Quanto a sede deve punir. Risco: virar uma barra de fome comum.
- Se a cura entre ondas (hoje 10%) some de vez.
- Arma do Encourado: hoje o golpe é um rastro abstrato (garras, facão, ferrão de vaqueiro?).
