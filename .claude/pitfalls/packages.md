---
paths: ["Packages/manifest.json", "**/packages.config", "**/*.asmdef"]
---

# Грабли: пакеты и зависимости

Пакетный менеджер, NuGetForUnity и плагины. Читать до того, как ставить или обновлять зависимость.

Формат записи: симптом — причина — что делать. Наступил на новые — допиши сюда, это дешевле, чем разбираться повторно.

## Пакет тянет за собой чужую зависимость и ломает сборку

**Симптом.** Поставили безобидную библиотеку атрибутов Tri Inspector — проект перестал компилироваться с ошибкой внутри пакета `com.unity.localization`: `'ISet<string>' does not contain a definition for 'RemoveWhere'`.

**Причина.** В `package.json` Tri Inspector объявлена зависимость `com.unity.localization`. UPM подтянул Localization 1.5.8, а тот несовместим с установленным у нас Addressables 4.x.

**Что делать.** Перед установкой UPM-пакета из git смотреть его `package.json` на предмет `dependencies`. Пустой `dependencies` — хороший знак (так у SaintsField, который в итоге и взяли). Если зависимость уже подтянулась и ломает сборку — искать источник через `Packages/packages-lock.json`: там у каждого пакета видно `depth` и его собственные зависимости.

## Ошибка компиляции внутри пакета, который мы не ставили

**Симптом.** В консоли ошибка в файле из `Library/PackageCache/<чужой-пакет>`.

**Причина.** Это транзитивная зависимость. Мы её не выбирали, её притащил другой пакет.

**Что делать.** `grep -B2 -A6 '"<имя-пакета>"' Packages/packages-lock.json` покажет, кто именно её просит.

## NuGetForUnity: `Restore Packages` не ставит зависимости

**Симптом.** Прописали в `Assets/packages.config` пакет R3, сделали `NuGet/Restore Packages` — DLL появилась, но проект не компилируется: `The type or namespace name 'TimeProvider' could not be found`.

**Причина.** `Restore` восстанавливает ровно то, что перечислено в `packages.config`, и не разрешает зависимости. Разрешение делает установка через окно `Manage NuGet Packages` или API.

**Что делать.** Ставить через API, он и зависимости подтянет, и `packages.config` перепишет правильно:

```csharp
var p = new NugetForUnity.Models.NugetPackageIdentifier("R3", "1.3.1");
NugetForUnity.NugetPackageInstaller.InstallIdentifier(p, refreshAssets: true, isSlimRestoreInstall: false, allowUpdateForExplicitlyInstalled: true);
```

Вызвать это можно прямо из живого редактора: `unity command eval --code '...'`. Проверить нужные версии зависимостей заранее можно в nuspec: `https://api.nuget.org/v3-flatcontainer/<id>/<version>/<id>.nuspec` — смотреть группу `.NETStandard2.1`.

## Плагин, лежащий исходниками, не виден из наших сборок

**Симптом.** Библиотека лежит в `Assets/Plugins/`, но сборка `_Project.Shared` её не видит.

**Причина.** Исходники без `asmdef` попадают в `Assembly-CSharp`, а сборки с asmdef на неё не ссылаются.

**Что делать.** Дать плагину свой `asmdef`. У Zenject и FishNet он свой уже есть. На DLL это не распространяется: precompiled-сборки (Entitas, NuGet-пакеты) подключаются автоматически, пока в asmdef не выставлен `overrideReferences`.

---
