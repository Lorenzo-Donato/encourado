# Changelog

## Demo v1 (2026-12-31)

- "Jogar" abre a demo: Bodega, terreiro e caatinga numa cena contínua. A arena antiga continua em "Arena de teste".
- Kit do Lu: peixeira abre o Talho, facão detona, chicote puxa, esquiva segurada vira investida, passo leve, aparar, execução com 35% de vida e Frenesi por variedade.
- Compadre Fulô: treino de sete lições, missão das moedas, três trilhas de melhoria, consumíveis e regeneração do equipamento a cada 3 mortes. Chave "Upgrades Grátis" no balcão, desligada por padrão.
- Itens: cachaça, garrafa de fogo, escudo de fumaça canalizado e pemba com fumo para voltar ao terreiro.
- Relógio contínuo com paletas cordel-16 de dia, entardecer e noite. Bicho zumbificado só a partir da 0h. A interface fica sempre no dia.
- Morte custa metade das moedas e 3 horas. O progresso fica salvo entre sessões.
- Diálogos em português e inglês com os seis bustos 16:9 transparentes, quadros de impacto e controles de toque próprios.
- `--demo-film` joga um roteiro de cenas para gravar vídeo na nuvem com o Movie Maker do Godot.
- Corrigido: Lu morria em pé, porque o quadro da queda não avançava.

## Playtest no celular (2026-12-29)

- Controles de toque: alavanca flutuante, cinco botões e pausa. Voltar do Android pausa; sair do aplicativo também.
- No celular a arena ocupa a tela inteira, os menus têm linhas mais altas e "Trocar visual do Encourado" fica na pausa.
- Exportação para Android funcionando. No computador nada muda.

## Caatinga e tela inicial (2026-12-26)

- Tela inicial com letreiro em estilo de xilogravura, menu, ajuda, opções e tela cheia. Teclado, mouse e controle.
- Novo elenco: caititu, carcará (voa), xique-xique, tatu-peba e Boi da Seca. O anterior foi para `assets/reserva/`.
- Cenário: casa de taipa, carro de boi, juazeiro, cerca de varas, macambira, coroa-de-frade, cruz de estrada e caatinga fechada em volta.
- Criaturas são apresentadas na primeira aparição. Planta solta seiva.
- Sombras do cenário seguem a silhueta de cada objeto, no lugar da elipse genérica.
- Corrigido: o controle não confirmava nem voltava nos menus.

## Revisão pós-playtest (2026-12-26)

- Combate: fôlego, sangue reclamável, sede em três estados, devorar, guarda, projéteis e cobertura; papéis separados para leve, pesado e giro.
- Inimigos: cuspidor (à distância) e cascudo (guarda). Inimigos contornam obstáculos.
- Arte: três propostas do Encourado em 8 direções (F10 alterna), monstros refeitos, chão com transições, pedras, muro, árvore e arbusto. Mandacaru preservado.
- O Encourado aparece através de quem o cobre.
- HUD com vida recuperável, fôlego e sede. Teclas de depuração só em build de desenvolvimento ou com `-- --dev`.
- Testes de estratégia e de campanha com bots.

## Não lançado (2026-12-25)

- Fundação: projeto Godot 4.8 .NET, core em C# puro, testes, presets de exportação e documentação.
- Arena de combate: combos, pesado, giro, esquiva, investida, arremesso, dois inimigos, cinco ondas e modo infinito.
- Opções de tremor, clarões, partículas, sangue, som e idioma (pt-BR e inglês).
- Conjunto de referência v1 do PixelLab, ainda fora do jogo.
- Ferramentas de depuração, bot de teste, verificação de entradas e gerador de assets provisórios.
