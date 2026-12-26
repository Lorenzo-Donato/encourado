# Balanceamento

Fonte dos números: `content/combat/combat.json` e `content/encounters/sandbox.json`. F8 recarrega com o jogo aberto (modo dev).
Tudo aqui vem de **bots**. Eles miram e reagem melhor que gente e não medem diversão.

## O que o playtest apontou e a causa

O pesado resolvia tudo. Causa nos dados: 34 de dano contra 30 de vida do inimigo comum (hoje, o caititu), em todos do arco, sem custo. Os bots antigos não mostravam isso; quem achou foi o playtest humano.

## Papel de cada golpe

| Golpe | Fôlego | Papel | Limite |
|---|---|---|---|
| Leve 1 e 2 | devolve 5 | recupera sangue e fôlego, interrompe **um** alvo | vizinhos levam metade e não param; não abre guarda |
| Leve 3 | devolve 8 | arremessa | termina longo |
| Pesado | 25 | quebra guarda, derruba bruto | dano cai para 55% a cada alvo |
| Giro | 40 | abre espaço no enxame | não quebra guarda nem para o boi |

## Estratégias em encontros fixos (24 lutas cada, esquiva de 45%, evasiva 95%)

Nota = vitórias x 100 - dano x 0,4 - segundos x 0,6. Teste `No_single_attack_dominates`.

| Encontro | Mista | Só leve | Só pesado | Leve-leve-giro | Juntar horda | Evasiva |
|---|---|---|---|---|---|---|
| enxame | 87 | 86 | 40 (96% de vitórias) | 90 | 62 | 88 |
| brutos | 76 | 61 | 69 | 58 | 49 | 85 |
| misto | 73 | 73 | -11 (54% de vitórias) | 67 | 48 | 81 |
| à distância | 84 | 84 | 32 (83% de vitórias) | 85 | 55 | 83 |
| guarda | 80 | 81 | 36 (83% de vitórias) | 82 | 63 | 84 |
| rasante | 87 | 87 | 42 (83% de vitórias) | 89 | 74 | 90 |

Leitura: nenhum golpe único vence em todos. Só pesado virou a pior escolha contra grupos; juntar a horda continua viável, porém lento. **Ponto fraco:** só leve empata com a mista em cinco dos seis encontros e perde com folga apenas contra brutos.

## Campanha até a morte ou 5 minutos (24 lutas)

| Bot | Ondas vencidas | Vivo aos 5 min |
|---|---|---|
| Mista, nunca esquiva | 7,5 | |
| Mista, esquiva 50% | 8,6 | 0% |
| Mista, esquiva 50%, sem devorar | 8,1 | 0% |
| Mista, esquiva 90% | 10,7 | 33% |
| Leve-leve-giro, nunca esquiva | 6,8 | 0% |

Antes da revisão, leve-leve-giro sem esquiva sobrevivia em 95% das lutas (14,0 ondas). O teste `No_dodge_free_loop_survives_and_devouring_pays_off` impede a volta.

## Sangue reclamável

55% do dano recebido fica recuperável, com teto de 40. Espera 1 s e escoa 14 por segundo. Só golpes que acertam devolvem. Não há cura infinita: o total recuperado nunca passa do que foi perdido.

## Hipóteses para o próximo playtest

- O fôlego é percebido como ritmo ou como castigo?
- 30 ticks de devorar é risco justo?
- O pesado ainda é gostoso, mesmo sem limpar a tela?
