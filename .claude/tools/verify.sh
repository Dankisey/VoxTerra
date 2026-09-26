#!/usr/bin/env bash
# Перекомпилирует проект в открытом редакторе и гоняет edit-mode тесты.
cd /f/UnityProjects/CubePG || exit 1

unity command recompile --format json >/dev/null 2>&1
for i in $(seq 1 150); do
  s=$(unity command recompile_status --format json 2>&1 | grep '"result"')
  case "$s" in *completed*|*'failed\":true'*) break;; esac
done
echo "COMPILE: $s"
case "$s" in *'failed\":true'*) unity command get_console_logs --format json 2>&1 | grep -o 'error CS[^"]*' | sort -u | head -30; exit 1;; esac

for i in $(seq 1 200); do
  unity command eval 'return 1;' --format json 2>&1 | grep -q '"success": true' && break
done

unity command run_tests --mode editor --async_tests true --format json 2>&1 | grep -o '"result": "[a-z]*"'
for i in $(seq 1 300); do
  s=$(unity command test_status --format json 2>&1 | grep '"result"')
  case "$s" in *running*|*Running*) ;; *) break;; esac
done
echo "TESTS: $(echo "$s" | grep -o 'total[^}]*' | head -1)"
echo "$s" | grep -o 'FullName[^,]*,[^,]*"Status\\": \\"Failed' | head -20
