#!/usr/bin/env bash
# Перекомпилирует проект в открытом редакторе и гоняет edit-mode тесты.
# Ответы CLI разбираются как JSON: с pipeline 0.8 поле result стало объектом.
cd /f/UnityProjects/CubePG || exit 1

field() {
  python -c "import sys,json
d=json.load(sys.stdin)['data']['result']
for key in sys.argv[1].split('.'):
    d=d.get(key) if isinstance(d,dict) else None
print(d)" "$1" 2>/dev/null
}

unity command recompile --format json >/dev/null 2>&1
for i in $(seq 1 150); do
  status=$(unity command recompile_status --format json 2>/dev/null)
  state=$(echo "$status" | field status)
  failed=$(echo "$status" | field failed)
  case "$state" in completed|up_to_date) break;; esac
  [ "$failed" = "True" ] && break
done
echo "COMPILE: $state failed=$failed"

if [ "$failed" = "True" ]; then
  echo "$status" | python -c "import sys,json; [print(e) for e in json.load(sys.stdin)['data']['result']['errors']]" | head -30
  exit 1
fi

for i in $(seq 1 200); do
  unity command eval 'return 1;' --format json 2>&1 | grep -q '"success": true' && break
done

unity command run_tests --mode editor --async_tests true --format json >/dev/null 2>&1
for i in $(seq 1 300); do
  status=$(unity command test_status --format json 2>/dev/null)
  state=$(echo "$status" | field status)
  case "$state" in running|Running|None|'') ;; *) break;; esac
done

echo "TESTS: $(echo "$status" | field summary)"
echo "$status" | python -c "import sys,json
for r in json.load(sys.stdin)['data']['result'].get('results', []):
    if r.get('Status') == 'Failed':
        print(r['FullName'], '|', (r.get('Message') or '').strip()[:300])" | head -20
