---
paths: ["**/.gitattributes", "**/.gitignore"]
---

# Git

## LF will be replaced by CRLF

core.autocrlf=true и text-правила выкладывают CRLF в рабочее дерево, в git нормализуют LF. Предупреждение не означает дифф всего файла. Проверка: `git ls-files --eol`, текстовые блобы i/lf. Почему нет text=auto — [architecture.md](../decisions/architecture.md).

## Редактор добавил незапрошенные изменения

После импорта/перезапуска/play mode Unity может переписать ProjectSettings и сцены. Перед коммитом читай полный git status и дифф этих файлов. Случай потери InputSystem_Actions из preloadedAssets — [unity-editor.md](unity-editor.md).