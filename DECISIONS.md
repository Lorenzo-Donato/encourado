# Decisões

| # | Decisão | Classe | Motivo |
|---|---|---|---|
| 1 | Godot 4, C#, Git, PixelLab | Aprovada pelos criadores | Briefing |
| 2 | Godot 4.8 .NET com `net10.0` | Proposta | Versão estável atual; 4.8 exige .NET 10 ou mais novo |
| 3 | Simulação em C# puro, com colisão própria | Proposta | Testes e bots rápidos; ver custos em ARCHITECTURE.md |
| 4 | 640 x 360, tiles de 32, quadros de 48 | Experimental | 32 vem do briefing; o resto foi escolhido por legibilidade de horda |
| 5 | Hitstop por ator, não global | Experimental | Congelar tudo com 20 inimigos travaria o ritmo |
| 6 | Esquiva protege, investida não | Experimental | Dar função distinta a cada botão |
| 7 | Arremesso derruba outros e machuca em paredes | Experimental | Transforma a horda em ferramenta |
| 8 | Cura entre ondas reduzida de 30% para 10% | Experimental | Devorar e sangue reclamável assumem a cura |
| 9 | Devorar implementado; agarrão adiado | Experimental | Uma mecânica de risco por vez |
| 10 | PixelLab só pela API/MCP oficial | Proposta | Cláusula 2.2 dos termos |
| 11 | Validar Android em aparelho antes da M4 | Proposta | C# no Android ainda é experimental |
| 12 | Capítulos, chefes intermediários e finais | Em aberto | Briefing |
| 13 | Fôlego nunca impede a esquiva, só a enfraquece | Experimental | Sem fôlego o jogador ainda reage |
| 14 | Giro varre, pesado quebra guarda e bruto | Experimental | Com tudo num golpe só, o giro vencia todos os encontros |
| 15 | Personagens de 64 px, contra 48 e 96 | Proposta | 48 perde a roupa; 96 ocupa demais a tela de 360 e encolhe a horda. Ver `docs/arte/comparacao_escalas.png` |
| 16 | Encourado: propostas 1, 2 ou 3 | **Em aberto** | Só os criadores aprovam |
| 17 | Congelar mecânicas novas de combate até o próximo playtest | Proposta | Quatro sistemas entraram juntos |
| 18 | Inimigos vêm da fauna e flora da caatinga | Aprovada pelos criadores | Retorno da versão 2 |
| 19 | Elenco: caititu, carcará, xique-xique, tatu-peba, Boi da Seca | Proposta | Falta aprovação |

## Conselho crítico da revisão (2026-12-26)

Dois agentes independentes, somente leitura, revisaram a mudança: um de game feel e balanceamento, outro de QA, arquitetura e escopo. Arte, narrativa e pesquisa cultural **não** tiveram revisor independente.

| Achado | Resposta |
|---|---|
| Leve-leve-giro sem esquiva era quase imortal | Reproduzido e corrigido; virou teste |
| Devorar atrapalhava mais do que ajudava | 40 para 30 ticks; virou teste |
| Sangue reclamável barateava o erro | 70% para 55% |
| Frenesi só premiava | Bônus de recuperação removido |
| Inimigos travavam em quinas | Contorno com lado fixo; teste com todas as pedras |
| Golpes e devorar atravessavam muros | Corrigido; virou teste |
| Sangue reclamável passava da vida que falta | Corrigido; virou teste |
| F8 não movia pedras; F9 durante devorar matava duas vezes | Corrigidos |
| Botão some sem fôlego | O pedido espera na janela do buffer |
| Cuspidor atirava de fora da tela | Alcance 260 para 175 |
| `Sandbox` concentra demais; falta percepção | Aceito, entra nas M5 e M4 |

## Demo v1 (2026-12-31)

Fechado por Luiz Flor. Números marcados com * foram escolhidos na implementação e esperam o playtest.

| Assunto | Decisão |
|---|---|
| Zumbis | Só às 0h e às 3h. Às 18h e às 21h os bichos são comuns |
| Missão das moedas | Só acaba com todas as melhorias compradas |
| Melhorias | Permanentes. A cada 3* mortes o equipamento gasta e elas param de valer até regenerar (3* moedas por nível) |
| Economia* | 26 melhorias somam 645 moedas; limpar o mapa rende perto de 195. Um teste cobra a proporção |
| Escudo de fumaça | Canalizado: segurar aumenta. Teto de 40* em 2 s no cachimbo e 70* em 2,5 s no charuto |
| Busto | Horizontal, 16:9 (1280x720), fundo transparente. Sai da borda de baixo da caixa e passa um pouco da de cima |
| Regras em `core/demo/` | Testáveis sem a engine; cenas e scripts seguem a árvore `scenes/` e `scripts/` do pacote de produção |
| Noite por LUT, luz por pontilhado | Tudo fica nas 16 cores: perto do lampião a cor volta à do dia. Não usa `PointLight2D`, que criaria tons fora da paleta |
| Contorno #180E12 | Fica fora das 16 cores; na troca de paleta acompanha o Nanquim |

## Trilha da Demo v1.1 (2026-12-31)

Pedido de Luiz Flor. Números marcados com * foram escolhidos na implementação.

| Assunto | Decisão |
|---|---|
| Identidade | Forró pé-de-serra com heavy metal. Sanfona em Ré Lídio b7, guitarra Drop-D em Ré Frígio; nos compassos 9 a 12 a mesma frase passa pelos dois modos |
| Camadas | Dia e noite são um `AudioStreamSynchronized`: a noite só abre o volume, nunca sai do compasso |
| 21h às 0h* | Continua a faixa do dia; a camada entra com os zumbis |
| Bodega à noite ou em Frenesi* | Só a base da Bodega; a camada pesada é da caatinga |
| Volumes* | Arquivos a -14 LUFS. No jogo a Bodega fica 4 dB abaixo, e dia mais noite somam perto de -13 LUFS |
| Violão | Gravação em `assets/audio/espacial2d/fulo_violao.ogg` parte junto com a base. `hubWithGuitarDb` em -80 troca a base por ela |
