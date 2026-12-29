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
