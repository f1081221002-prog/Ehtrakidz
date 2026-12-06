"""
Klien MCP minimal untuk PSD2Live (Streamable HTTP, 127.0.0.1:23871).
Dipakai untuk memeriksa / menyempurnakan rig Live2D secara otomatis tanpa membuka UI Cubism.

Contoh:
    from psd2live_mcp import Client
    c = Client(); print(c.tool("inspect", {"scope": "project"}))
    c.save_images(c.tool("view", {"request": {...}}), "out_prefix")
"""
import base64, json, os, sys, urllib.request, urllib.error
try:
    import winreg
except ImportError:
    winreg = None

ENDPOINT = os.environ.get("PSD2LIVE_MCP_ENDPOINT", "http://127.0.0.1:23871/mcp")

def _decode_prefs(value):
    out, i = [], 0
    while i < len(value):
        if value[i] == "/" and i + 1 < len(value):
            i += 1
            out.append("/" if value[i] == "/" else value[i].upper())
        else:
            out.append(value[i])
        i += 1
    return "".join(out)

def get_token():
    t = os.environ.get("PSD2LIVE_MCP_TOKEN")
    if t: return t
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\JavaSoft\Prefs\io\github\psd2live\agent") as k:
        v, _ = winreg.QueryValueEx(k, "agent_mcp_bearer_token")
    return _decode_prefs(v)

class Client:
    def __init__(self, timeout=300):
        self.token = get_token(); self.sid = None; self.timeout = timeout; self.n = 0
        self._rpc("initialize", {"protocolVersion": "2025-03-26", "capabilities": {},
                                 "clientInfo": {"name": "claude-code-l2d", "version": "1.0"}})
        self._notify("notifications/initialized")

    def _post(self, payload):
        h = {"Accept": "application/json, text/event-stream", "Authorization": f"Bearer {self.token}",
             "Content-Type": "application/json"}
        if self.sid: h["Mcp-Session-Id"] = self.sid
        req = urllib.request.Request(ENDPOINT, data=json.dumps(payload).encode("utf8"), headers=h, method="POST")
        with urllib.request.urlopen(req, timeout=self.timeout) as r:
            sid = r.headers.get("Mcp-Session-Id")
            if sid: self.sid = sid
            body = r.read().decode("utf8")
            ctype = r.headers.get("Content-Type", "")
        if "text/event-stream" in ctype:
            msgs = []
            for block in body.split("\n\n"):
                data = "\n".join(l[5:].lstrip() for l in block.splitlines() if l.startswith("data:"))
                if data.strip(): msgs.append(json.loads(data))
            return msgs
        return [json.loads(body)] if body.strip() else []

    def _notify(self, method, params=None):
        p = {"jsonrpc": "2.0", "method": method}
        if params: p["params"] = params
        try: self._post(p)
        except urllib.error.HTTPError: pass

    def _rpc(self, method, params=None):
        self.n += 1
        msgs = self._post({"jsonrpc": "2.0", "id": self.n, "method": method, "params": params or {}})
        for m in msgs:
            if m.get("id") == self.n:
                if "error" in m: raise RuntimeError(json.dumps(m["error"], ensure_ascii=False))
                return m.get("result")
        raise RuntimeError("tidak ada balasan untuk " + method)

    def tools(self):
        return self._rpc("tools/list")["tools"]

    def tool(self, name, args=None):
        """Panggil alat. Mengembalikan dict {text:[...], images:[(mime,b64)...], raw:...}"""
        res = self._rpc("tools/call", {"name": name, "arguments": args or {}})
        out = {"text": [], "images": [], "isError": res.get("isError", False), "raw": res}
        for c in res.get("content", []):
            if c.get("type") == "text": out["text"].append(c["text"])
            elif c.get("type") == "image": out["images"].append((c.get("mimeType", "image/png"), c["data"]))
        return out

    @staticmethod
    def save_images(result, prefix):
        paths = []
        for i, (mime, b64) in enumerate(result["images"]):
            ext = "png" if "png" in mime else "jpg" if "jp" in mime else "bin"
            p = f"{prefix}_{i}.{ext}"
            with open(p, "wb") as f: f.write(base64.b64decode(b64))
            paths.append(p)
        return paths

    @staticmethod
    def text(result):
        return "\n".join(result["text"])

if __name__ == "__main__":
    c = Client()
    for t in c.tools(): print(t["name"])
