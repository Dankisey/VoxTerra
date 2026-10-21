---
paths: ["Packages/manifest.json", "**/packages.config", "**/*.asmdef"]
---

<a id="пакеты-и-зависимости"></a>

# Packages and dependencies

<a id="tri-inspector-сломал-сборку-localization"></a>

## Tri Inspector broke the Localization build

`ISet<string>.RemoveWhere` in com.unity.localization: Tri Inspector pulled in Localization 1.5.8, incompatible with Addressables 4.x. Read package.json/dependencies before installation. Find the source of transitive dependencies through depth/dependencies in packages-lock.json. The project uses SaintsField with no dependencies.

<a id="ошибка-в-пакете-который-не-ставили"></a>

## Error in a package that was not installed directly

An error from Library/PackageCache may come from a transitive dependency. Find the package and its consumers in the lock file: `rg -n -B 2 -A 6 '"<package-name>"' Packages/packages-lock.json`.

<a id="restore-не-разрешает-nuget-зависимости"></a>

## Restore does not resolve NuGet dependencies

The R3 DLL appeared, but TimeProvider was missing: Restore restores only entries in packages.config. Installation through Manage NuGet Packages/API resolves dependencies and updates the list:

```csharp
var p = new NugetForUnity.Models.NugetPackageIdentifier("R3", "1.3.1");
NugetForUnity.NugetPackageInstaller.InstallIdentifier(p, refreshAssets: true, isSlimRestoreInstall: false, allowUpdateForExplicitlyInstalled: true);
```

Check versions in the .NETStandard2.1 group at `https://api.nuget.org/v3-flatcontainer/<id>/<version>/<id>.nuspec`.

<a id="исходники-плагина-не-видны-из-asmdef"></a>

## Plugin sources are not visible from an asmdef

Without an asmdef, the plugin goes into Assembly-CSharp, which our assemblies cannot access. Give it its own asmdef. Precompiled DLLs are referenced automatically unless overrideReferences is enabled.

<a id="после-обновления-cli-редактор-собирается-игрок-не-линкуется"></a>

## Editor compiles after a CLI update, but the player fails to link

2026-09-28: pipeline 0.5→0.8, `IL1010: Assembly 'R3.Unity' cannot be loaded ... 'R3' reference`. The old package included System.Runtime.CompilerServices.Unsafe and System.Collections.Immutable; the new one renamed them with UnityPipeline. NuGetForUnity treated the dependencies as already available in Unity and omitted them from the build.

Both are now installed explicitly at **6.0.0**. The slim flag bypasses the “already in Unity” check:

```csharp
NugetPackageInstaller.InstallIdentifier(new NugetPackageIdentifier(id, "6.0.0"), true, true, true);
```

If restore removes the DLLs, check again. Editor compilation/tests do not replace a player link check.
