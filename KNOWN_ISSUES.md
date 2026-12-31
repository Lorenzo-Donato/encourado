# Problemas conhecidos

- **Só leve ainda rende quase tanto quanto a mistura** em cinco de seis encontros de bot (BALANCING.md).
- **Animações do PixelLab trazem rastros brancos embutidos** em alguns quadros de golpe, e em poucos casos o corpo gira: P3 atacando para o norte; o tatu ganha rastros claros ao atacar. Refazer só na proposta aprovada.
- A proposta 2 é escura e a menos legível em horda. Os chapéus ainda lembram capacete de aba; conferir com fotos de vaqueiros.
- Caititu e boi não têm animação própria de ataque para o norte: usam a caminhada.
- A escala dos bichos é de jogo, não real: caititu e tatu têm quase a altura do Encourado.
- Mandacaru (pixel maior) e pedras novas têm densidades de pixel diferentes.
- **Android exporta, mas nunca foi executado em aparelho.** Desempenho, som e toque reais ainda não foram conferidos.
- Android usa o ícone padrão do Godot.
- **Windows exporta, mas nunca foi executado.**
- No toque não há mira livre: parado, o golpe vai para o inimigo mais perto; andando, para onde a alavanca aponta. Os controles não podem ser remapeados no jogo. Controle físico não foi testado, só eventos simulados.
- `--import` imprime um erro sobre `shutdown_adb_on_exit`. Inofensivo.

## Demo v1

- As folhas de combate são as antigas. Aparar, chicote, beber, fumar e riscar o chão usam poses existentes com desenho por cima, até chegarem as folhas de 8 direções.
- O Lu que se remonta no Ponto Riscado (arte nova) tem visual diferente do Lu de combate (arte antiga).
- A Ceifa 360° quase não pega quem está em volta: a peixeira leva o Lu para a frente e o bando fica fora do alcance (visto no vídeo de 31/12).
- Os bustos têm uma borda fina semitransparente (0,2% da imagem), fora da regra de alfa cheio dos sprites; em pintura não aparece na tela.
- Não há gravação do violão. O som espacial toca sozinho quando existir `assets/audio/espacial2d/fulo_violao.ogg`.
- A trilha é sintetizada e foi conferida por medição (loop, sincronia, volume, mono), não de ouvido nem em celular de verdade.
- Das 21h às 0h toca a faixa do dia: a camada pesada entra junto com os zumbis, à 0h.
- As falas são **Proposta**, à espera dos criadores.
- Bicho zumbificado é a mesma folha com outra cor.
- Economia e dificuldade foram conferidas por conta e por robô, não por gente jogando.
