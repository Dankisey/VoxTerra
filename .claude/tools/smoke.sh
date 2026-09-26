#!/usr/bin/env bash
# Входит в Play, поднимает хост, ждёт мира и игрока, печатает не-Log сообщения консоли, выходит из Play.
cd /f/UnityProjects/CubePG || exit 1

unity command save_all --format json >/dev/null 2>&1
unity command clear_console --format json >/dev/null 2>&1
unity command editor_play --format json >/dev/null 2>&1
for i in $(seq 1 40); do
  unity command eval 'return UnityEditor.EditorApplication.isPlaying;' --format json 2>&1 | grep -q '"result": true' && break
done

unity command eval 'var nm = FishNet.InstanceFinder.NetworkManager; nm.ServerManager.StartConnection(); nm.ClientManager.StartConnection(); return "started";' --format json >/dev/null 2>&1

for i in $(seq 1 60); do
  r=$(unity command eval 'var c = UnityEngine.GameObject.Find("Chunks"); return c == null ? 0 : c.transform.childCount;' --format json 2>&1 | grep -o '"result": [0-9]*' | grep -o '[0-9]*$')
  [ -n "$r" ] && [ "$r" -gt 50 ] && break
done
echo "CHUNKS: $r"
unity command eval 'var ps = UnityEngine.Object.FindObjectsByType<_Project.Code.Shared.Net.PlayerNetworkBridge>(UnityEngine.FindObjectsSortMode.None); return ps.Length + " players";' --format json 2>&1 | grep '"result": "'

unity command editor_stop --format json >/dev/null 2>&1
for i in $(seq 1 40); do
  unity command eval 'return UnityEditor.EditorApplication.isPlaying;' --format json 2>&1 | grep -q '"result": false' && break
done

echo "CONSOLE (non-Log):"
unity command get_console_logs --format json 2>&1 | python -c "import sys,json; d=json.load(sys.stdin); [print(l['type'], '|', l['message'][:300]) for l in d['data']['result']['logs'] if l['type']!='Log']"
