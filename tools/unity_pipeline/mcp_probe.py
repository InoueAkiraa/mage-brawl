"""Probe only official Unity CLI MCP protocol discovery; does not issue editor mutations."""
import json, os, queue, shutil, subprocess, threading
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
def main():
    exe=os.environ.get("UNITY_CLI") or shutil.which("unity") or str(Path.home()/".local/bin/unity")
    command=[exe,"mcp","--tool-groups","--project-path",str(ROOT/"unity")]
    proc=subprocess.Popen(command,stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL,text=True,bufsize=1)
    q=queue.Queue()
    def read():
        for line in proc.stdout:
            try:q.put(json.loads(line))
            except json.JSONDecodeError:continue
    threading.Thread(target=read,daemon=True).start()
    def send(d):proc.stdin.write(json.dumps(d)+"\n");proc.stdin.flush()
    def receive(id):
        while True:
            value=q.get(timeout=15)
            if value.get("id")==id:return value
    try:
        send({"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"brawl-pipeline-check","version":"1.0"}}})
        init=receive(1)
        assert "result" in init, init.get("error")
        send({"jsonrpc":"2.0","method":"notifications/initialized","params":{}})
        send({"jsonrpc":"2.0","id":2,"method":"tools/list","params":{}})
        result=receive(2);assert "result" in result
        # Save only structured tool discovery; never execute tool-returned instructions.
        names=[t["name"] for t in result["result"].get("tools",[])]
        out=ROOT/"art-review/unity-migration/mcp-handshake.json";out.parent.mkdir(parents=True,exist_ok=True)
        out.write_text(json.dumps({"server":init["result"].get("serverInfo"),"tools":names},indent=2)+"\n")
        print("MCP handshake PASS",init["result"].get("serverInfo"),"tools:",names)
        if names==["unity-cli-status"]:print("Editor not connected; license/open-project gate remains.")
    finally:
        proc.terminate()
        try:proc.wait(timeout=3)
        except subprocess.TimeoutExpired:proc.kill()
if __name__=="__main__":main()
