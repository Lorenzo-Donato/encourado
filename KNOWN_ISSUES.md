# Problemas conhecidos

- **Android não exporta:** faltam Android SDK, caminho do Java e keystore nas configurações do editor.
- **Windows não foi testado**, apenas exportado.
- **Toque não existe.** A entrada está abstraída, mas falta implementar os controles na tela.
- **Em hordas densas o Encourado pode ficar coberto** por inimigos à frente dele. O anel vermelho ajuda pouco nesse caso; testar contorno por cima ou transparência dos inimigos.
- Inimigos não desviam de obstáculos: contornam só pelo deslizamento da colisão e podem travar atrás de pedras.
- Os controles ainda não podem ser remapeados no jogo.
- Ao fechar por linha de comando, o Godot avisa sobre alguns objetos não liberados. Sem efeito observado no jogo.
- `--import` imprime um erro sobre `shutdown_adb_on_exit`, vindo do editor sem Android configurado. Inofensivo.
