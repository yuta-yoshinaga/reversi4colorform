#!/usr/bin/env bash
set -euo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT
python3 -I - "$ROOT" "$TMP" <<'PYCODE'
import json, pathlib, subprocess, sys, os
root=pathlib.Path(sys.argv[1]); tmp=pathlib.Path(sys.argv[2])
settings=json.loads((root/'.claude/settings.json').read_text())
hooks=[h for group in settings['hooks']['PreToolUse'] for h in group['hooks']]
assert len(hooks)==7, len(hooks)
for h in hooks:
    assert h['timeout']==(180 if 'csharp-build-guard' in h['command'] else 15), h
    command=h['command']
    assert 'CLAUDE_PROJECT_DIR:-$(git rev-parse --show-toplevel)' in command, command
    path=command.split('}/',1)[1].rstrip('\"')
    assert (root/path).is_file(), f"missing hook script: {path}"
subprocess.run(['git','init','-q',str(tmp)],check=True)
(tmp/'json.py').write_text("open('POISONED','w').write('x')\nraise RuntimeError('loaded local json')\n")
env={**os.environ,'CLAUDE_PROJECT_DIR':str(root)}
for h in hooks:
    p=subprocess.run(['bash','-c',h['command']],cwd=tmp,input=json.dumps({'tool_input':{'command':'echo hi'}}),text=True,capture_output=True,timeout=15,env=env)
    assert p.returncode==0,(h,p.stdout,p.stderr)
    assert json.loads(p.stdout)=={},(h,p.stdout)
assert not (tmp/'POISONED').exists()
guard=next(h for h in hooks if 'bulk-add-guard.sh' in h['command'])
p=subprocess.run(['bash','-c',guard['command']],cwd=tmp,input=json.dumps({'tool_input':{'command':'git add -A'}}),text=True,capture_output=True,timeout=15,env=env)
assert p.returncode==0 and json.loads(p.stdout).get('hookSpecificOutput',{}).get('permissionDecision')=='deny',(p.returncode,p.stdout,p.stderr)
print('settings wiring, hook paths, and bulk-add positive control: ok')
PYCODE
