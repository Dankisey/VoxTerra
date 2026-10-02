---
paths: ["Packages/manifest.json", "**/packages.config", "**/*.asmdef"]
---

# Пакеты и зависимости

## Tri Inspector сломал сборку Localization

`ISet<string>.RemoveWhere` в com.unity.localization: Tri Inspector подтянул Localization 1.5.8, несовместимую с Addressables 4.x. Перед установкой читай package.json/dependencies; источник транзитивной зависимости — depth/dependencies в packages-lock.json. В проекте выбран SaintsField без зависимостей.

## Ошибка в пакете, который не ставили

Ошибка из Library/PackageCache может принадлежать транзитивной зависимости. Ищи пакет и его потребителей в lock: `rg -n -B 2 -A 6 '"<имя-пакета>"' Packages/packages-lock.json`.

## Restore не разрешает NuGet-зависимости

R3 DLL появилась, но TimeProvider не найден: Restore восстанавливает только перечисленное в packages.config. Установка через Manage NuGet Packages/API разрешает зависимости и обновляет список:

```csharp
var p = new NugetForUnity.Models.NugetPackageIdentifier("R3", "1.3.1");
NugetForUnity.NugetPackageInstaller.InstallIdentifier(p, refreshAssets: true, isSlimRestoreInstall: false, allowUpdateForExplicitlyInstalled: true);
```

Проверка версий — группа .NETStandard2.1 в `https://api.nuget.org/v3-flatcontainer/<id>/<version>/<id>.nuspec`.

## Исходники плагина не видны из asmdef

Без asmdef плагин попадает в Assembly-CSharp, недоступную нашим сборкам. Дай ему собственный asmdef. Precompiled DLL подключаются автоматически, если overrideReferences не включён.

## После обновления CLI редактор собирается, игрок не линкуется

2026-09-28: pipeline 0.5→0.8, `IL1010: Assembly 'R3.Unity' cannot be loaded ... 'R3' reference`. Старый пакет приносил System.Runtime.CompilerServices.Unsafe и System.Collections.Immutable, новый переименовал их с UnityPipeline. NuGetForUnity считал зависимости уже доступными в Unity и не включал в билд.

Обе установлены явно, **6.0.0**. Slim-флаг обходит проверку «уже в Unity»:

```csharp
NugetPackageInstaller.InstallIdentifier(new NugetPackageIdentifier(id, "6.0.0"), true, true, true);
```

Если restore удалит DLL, повтори проверку. Компиляция/тесты редактора не заменяют проверку линковки игрока.