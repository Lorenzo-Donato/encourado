#!/usr/bin/env python3
"""Cliente mínimo do servidor MCP oficial do PixelLab. Só biblioteca padrão.

Uso: tools/pixellab.py list | tools/pixellab.py call FERRAMENTA '{"arg": 1}'
Token: variável PIXELLAB_TOKEN ou o servidor "pixellab" configurado no Claude Code. Nunca é impresso nem salvo.
"""
import json, os, sys, urllib.request
from pathlib import Path

URL = "https://api.pixellab.ai/mcp"


def token():
    if os.environ.get("PIXELLAB_TOKEN"):
        return os.environ["PIXELLAB_TOKEN"]
    config = json.loads((Path.home() / ".claude.json").read_text())
    root = str(Path(__file__).resolve().parent.parent)
    header = config["projects"][root]["mcpServers"]["pixellab"]["headers"]["Authorization"]
    return header.removeprefix("Bearer ")


class Client:
    def __init__(self):
        self.headers = {"Authorization": f"Bearer {token()}", "Content-Type": "application/json",
                        "Accept": "application/json, text/event-stream", "User-Agent": "mcp-client/1.0"}
        self.id = 0
        self.rpc("initialize", {"protocolVersion": "2025-06-18", "capabilities": {},
                                "clientInfo": {"name": "asset-pipeline", "version": "1.0"}})
        self.rpc("notifications/initialized", None, notify=True)

    def rpc(self, method, params, notify=False):
        body = {"jsonrpc": "2.0", "method": method}
        if params is not None:
            body["params"] = params
        if not notify:
            self.id += 1
            body["id"] = self.id
        with urllib.request.urlopen(urllib.request.Request(URL, json.dumps(body).encode(), self.headers), timeout=180) as r:
            if r.headers.get("mcp-session-id"):
                self.headers["mcp-session-id"] = r.headers["mcp-session-id"]
            text = r.read().decode()
        if notify:
            return None
        if "data:" in text and not text.lstrip().startswith("{"):
            text = [l[5:] for l in text.splitlines() if l.startswith("data:")][-1]
        reply = json.loads(text)
        if "error" in reply:
            raise SystemExit(f"Erro do PixelLab: {reply['error']}")
        return reply["result"]

    def call(self, tool, args):
        result = self.rpc("tools/call", {"name": tool, "arguments": args})
        text = "\n".join(c.get("text", f"[{c['type']}]") for c in result.get("content", []))
        return ("ERRO: " if result.get("isError") else "") + text


if __name__ == "__main__":
    if sys.argv[1:2] == ["list"]:
        print("\n".join(t["name"] for t in Client().rpc("tools/list", {})["tools"]))
    elif sys.argv[1:2] == ["call"] and len(sys.argv) >= 3:
        print(Client().call(sys.argv[2], json.loads(sys.argv[3]) if len(sys.argv) > 3 else {}))
    else:
        sys.exit(__doc__)
