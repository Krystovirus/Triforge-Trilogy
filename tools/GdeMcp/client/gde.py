"""A small MCP client for gde-mcp (stdio), to use the server from a script: with Server(exe, config) as s: s("sprite_info", name="x")."""
import base64, json, os, subprocess, sys


class ToolError(Exception):
    pass


class Server:
    def __init__(self, exe, *args, modern=False):
        self.modern, self.n, self.progress = modern, 0, []   # progress: what the server said of its long calls (ask with progressToken)
        self.p = subprocess.Popen([os.path.abspath(exe), *args], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
        if not modern:
            self.hello = self.ask("initialize", {"protocolVersion": "2025-11-25", "capabilities": {}, "clientInfo": {"name": "gde.py", "version": "1"}})
            self.send({"jsonrpc": "2.0", "method": "notifications/initialized"})

    def send(self, o):
        self.p.stdin.write((json.dumps(o) + "\n").encode()); self.p.stdin.flush()

    def raw(self, method, params=None):
        self.n += 1
        params = dict(params or {})
        if method == "tools/call":
            params["_meta"] = {"progressToken": self.n}
        if self.modern:
            params["_meta"] = params.get("_meta", {}) | {"io.modelcontextprotocol/protocolVersion": "2026-07-28", "io.modelcontextprotocol/clientCapabilities": {}}
        self.send({"jsonrpc": "2.0", "id": self.n, "method": method, "params": params})
        while True:
            line = self.p.stdout.readline()
            if not line:
                raise ToolError("the server ended")
            o = json.loads(line)
            if o.get("method") == "notifications/progress":
                assert o["params"]["progressToken"] == self.n, o
                self.progress.append(o["params"])
                continue
            assert o["id"] == self.n, o
            return o

    def ask(self, method, params=None):
        o = self.raw(method, params)
        if "error" in o:
            raise ToolError(o["error"])
        return o["result"]

    def __call__(self, tool, save=None, quiet=False, **args):
        """Calls a tool; its text comes back (and is printed); its first picture is written to save."""
        r = self.ask("tools/call", {"name": tool, "arguments": args})
        text = "\n".join(c["text"] for c in r["content"] if c["type"] == "text")
        pictures = [base64.b64decode(c["data"]) for c in r["content"] if c["type"] == "image"]
        if save and pictures:
            open(save, "wb").write(pictures[0])
        if r.get("isError"):
            raise ToolError(text)
        if not quiet:
            print(f"[{tool}] {text}", file=sys.stderr if quiet else sys.stdout)
        return text

    def __enter__(self):
        return self

    def __exit__(self, *_):
        self.p.stdin.close(); self.p.wait(30)
