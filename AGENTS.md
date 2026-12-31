# Regras para agentes e colaboradores

- Leia ROADMAP.md, DECISIONS.md e KNOWN_ISSUES.md antes de começar.
- Regras do jogo vão em `core/`, sem `using Godot`. A apresentação não altera a simulação.
- Números de balanceamento vão no JSON, não no código. Durações em ticks (60 por segundo).
- Texto visível ao jogador vai em `content/localization/ui.csv`, em pt_BR e en.
- Código em inglês; comentários, documentação e conteúdo em português.
- Antes de concluir: `dotnet test tests`, `--input-check`, `--menu-check`, `--smoke`, `--demo-check` e `--demo-touch-check`. Mudança visual exige olhar uma captura (`-- --shots=PASTA`).
- Mudou balanceamento? Atualize a tabela de BALANCING.md com a saída do teste de dificuldade.
- Sugestão narrativa entra como "Proposta". Só os criadores aprovam cânone.
- Todo asset entra em ASSET_REGISTRY.md. PixelLab só pela API/MCP oficial, sem comprar créditos.
- Nunca grave tokens ou senhas no repositório.
