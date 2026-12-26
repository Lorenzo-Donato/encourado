# Problemas conhecidos

- **Só leve ainda rende quase tanto quanto a mistura** em cinco de seis encontros de bot (BALANCING.md).
- **Animações do PixelLab trazem rastros brancos embutidos** em alguns quadros de golpe, e em poucos casos o corpo gira: P3 atacando para o norte; o tatu ganha rastros claros ao atacar. Refazer só na proposta aprovada.
- A proposta 2 é escura e a menos legível em horda. Os chapéus ainda lembram capacete de aba; conferir com fotos de vaqueiros.
- Caititu e boi não têm animação própria de ataque para o norte: usam a caminhada.
- A escala dos bichos é de jogo, não real: caititu e tatu têm quase a altura do Encourado.
- Mandacaru (pixel maior) e pedras novas têm densidades de pixel diferentes.
- **Android não exporta:** faltam Android SDK, caminho do Java e keystore.
- **Windows exporta, mas nunca foi executado.**
- Toque não existe. Os controles não podem ser remapeados no jogo. Controle físico não foi testado, só eventos simulados.
- Ao fechar, o Godot avisa sobre 4 objetos não liberados. Sem efeito observado.
- `--import` imprime um erro sobre `shutdown_adb_on_exit`. Inofensivo.
