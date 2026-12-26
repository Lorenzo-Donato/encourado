#!/usr/bin/env bash
# Abre o Godot .NET. Defina GODOT para usar outro executável. Ex.: ./godot.sh --path . -- --bot
set -euo pipefail
exec "${GODOT:-$HOME/.local/opt/godot-mono-4.8/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}" "$@"
