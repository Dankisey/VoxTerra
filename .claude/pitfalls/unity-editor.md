<a id="unity-cli-и-живой-редактор"></a>

# Unity CLI and live Editor

Read this file before long tasks; the unity command hook reminds you. Codex calls CLI through the installed unity-cli skill. Examples below show Editor operations. Verify results, not success/true.

<a id="graphics-ring-buffer-при-запуске-клиента"></a>

## Graphics Ring Buffer on client startup

2026-10-09, Unity 6000.3.22f1, Windows x64 Development Mono: an Editor-host with a separate client produced `Ran out of Graphics Ring Buffer space`. This is the `GfxDeviceClient` command ring, not `QualitySettings.asyncUploadBufferSize` or proof of exhausted VRAM. It is shared across graphics APIs; the test Vulkan build reproduced it too.

Default size in the checked UnityPlayer was 16777216 bytes (16 MiB). 32 MiB removed the warning with an already running host, but was insufficient for a new host/client startup. `gfx-ring-buffer-size=67108864` (64 MiB) in output `boot.config` passed that scenario; restoring the default had previously reproduced the warning. `GraphicsRingBufferBuild` adds the key after Windows x64 Player builds, including Build Profiles, and preserves other lines. It skips Dedicated Server. The key has no public PlayerSettings API: after Unity updates, recheck the native log on a real client.

Final fix check on 2026-10-09: client build Succeeded, 0 errors, 5 existing Pipeline/FishNet warnings. Output has exactly one key 67108864; a repeated callback leaves the file unchanged. Two new Editor-host/client starts at 64 MiB gave 0 ring warnings, two players, and 30 Hz. The final run used normal game resolution. No new Console errors after Stop Play; server build has no key.

<a id="dbufferclear-не-поддерживается-на-vulkan"></a>

## DBufferClear is unsupported on Vulkan

2026-10-09, Unity 6000.3.22f1 / URP 17.3: `DBufferClear shader is not supported on this GPU` at Windows Player startup came from stripping. PC Renderer has no Decal Renderer Feature. URP strips all DBufferClear MRT variants but keeps its reference in `UniversalRendererResources`. The build log had 0 Vulkan internal programs. This did not prove GPU incompatibility.

`DBufferClearShaderVariants` blocks scriptable stripping only for `Hidden/Universal Render Pipeline/DBufferClear`. Its `active` matches the stock URP stripper condition (`UniversalRenderPipeline.asset != null`). Without other active strippers, allowing removal of other shaders would strip their variants itself. Keep the stock resource reference; clearing it is unstable because of Unity `ResourcePath`/auto-reload. Global stripping remains enabled; packages/Renderer Features are unchanged.

Check: new build log has 1 Vulkan DBufferClear program. Fresh Windows Player build Succeeded, 0 errors, 5 existing Pipeline/FishNet warnings. After restart, Editor actually uses Vulkan. Editor-host accepted a normal Vulkan client, then the same build with `-force-d3d11`. Both had 2 players, 30 Hz, 0 DBufferClear/Graphics Ring Buffer messages. After Stop Play, Console had 0 errors/warnings. Recheck after URP updates; remove the workaround when stock builds keep required programs or exclude the resource.

<a id="сравнение-графических-api"></a>

## Comparing graphics APIs

Check on 2026-10-09, Unity 6000.3.22f1: separate Player, same build/camera/world, visible focused window, VSync 0, several repetitions in different orders. Wait for generation/meshing to finish, then warm up a full camera sweep. Measured frames must have 0 generation/mesh jobs. Close Editor and extra game processes; measure loaded-world and streaming scenarios separately.

FishNet `NetworkManager.UpdateFramerate` sets `Application.targetFrameRate = 500` after transport startup. Setting −1 in Awake was too early. For headroom comparisons, remove the cap after network readiness only in the test process. Do not change permanent settings/balance.

In this check, `Start-Process -WindowStyle Hidden` gave a black screenshot and zero render counters despite running simulation and an enabled Camera. The same build in a normal visible window drew the world and had nonzero counters. Exclude hidden runs: require a control frame, focus, and observed rendering before accepting values.

`Stopwatch` intervals between LateUpdate calls show game-loop rate. Mean `FrameTiming.cpuFrameTime` was a separate mean check. P99 is the threshold covering 99% of these intervals, not a display/input measurement. FrameTimingManager GPU time contained values around 1e13 ms; exclude such data. `IsFeatureEnabled = true` does not prove validity. Installed NVIDIA PresentMon 1.9.12728.0 ended a short trial with exit 1 and no CSV; system permissions were not changed for measurement.

Final values and scenario scope: [architecture.md](../decisions/architecture.md#графический-api-windows). Remove temporary camera/recording drivers after the separate test build. Restore Frame Timing Stats; do not replace the normal build with an instrumented build.

<a id="снимок-экрана-без-ui"></a>

## Screenshot without UI

The CLI `screenshot --view game` renders the camera and misses Screen Space Overlay UI Toolkit panels; a menu looks absent or undimmed. Use `capture_game_view --source screen --save_path <name>`. Its path is relative to `Assets/`: move the file to `Logs/Codex/YYYY-MM-DD/` and delete the folder and its `.meta`. Checked 2026-10-25: a 0.6 black overlay dims the world in such a capture.

<a id="пакетная-операция-зависла"></a>

## Package operation hangs

Another package operation is in progress / endless in_progress: a compile error prevented completion. Fix it first. If needed, edit manifest.json and call `UnityEditor.PackageManager.Client.Resolve();`. Repeated package_add/remove calls do not fix a busy tracker.

<a id="package_add-вернул-ошибку-после-установки"></a>

## Package_add reports an error after installation

Timed out after 25s may still leave a package installed. Check manifest.json (`rg '<package>' Packages/manifest.json`) and import state before retrying.

<a id="пачка-пакетных-команд-выполнила-одну"></a>

## A batch of package commands runs only one

The operation reloads the domain; later calls reach a busy Editor. Run one at a time and verify results.

<a id="eval-не-принимает-using"></a>

## Eval rejects using

Eval/eval_file execute as a method body. Fully qualify types without using directives; this also avoids ambiguous Object.

<a id="команды-зависли-процесс-responding"></a>

## Commands hang while the process is Responding

A modal dialog blocks the Editor loop but still pumps Windows messages. Editor.log may show Running N tests / timed out / Invalidated previous test run; CPU barely increases. Check:

```powershell
$a=(Get-Process -Id <pid>).CPU
Start-Sleep -Seconds 10
(Get-Process -Id <pid>).CPU - $a
```

Open Unity and read the dialog. Responding does not prove progress. Before long operations, leave Play mode and save the scene; end automatic Play/Stop cycles outside Play mode. Do not restart the Editor instead of reading its dialog.

Test filter: --filter <full class name> --filter_type testName. Valid types: testName, assembly, category; not Namespace. Use partial runs to diagnose failures, not before every full suite.

<a id="executemenuitemtrue-работа-не-сделана"></a>

## ExecuteMenuItem=true, but no work was done

Reserialize NetworkObjects only opens a window; Run Task starts work. Proof is changed prefab fields, not true. Programmatic equivalent through internal-method reflection:

```csharp
// Generator.GetNetworkObjects(null)
// each NetworkObject: RemoveDuplicateNetworkObjects(),
// ReserializeEditorSetValues(setWasActiveDuringEdit: true, setSceneId: false), SetDirty
// AssetDatabase.SaveAssets()
```

Scene reserialization is needed for scene NetworkObjects. Current Gameplay spawns player/mob prefabs. Apply the same rule to any menu wizard.

<a id="git-bash-изменил-путь-иерархии"></a>

## Git Bash changes a hierarchy path

MSYS turned /SceneContext into C:/Program Files/Git/SceneContext. Use instanceId from find_gameobjects or eval/GameObject.Find; //SceneContext also avoids conversion.

<a id="из-preloadedassets-пропал-inputsystem_actions"></a>

## InputSystem_Actions disappeared from preloadedAssets

After a crash restart, preloadedAssets:[] was observed; cause unknown. Input worked in Editor, but builds risked losing project-wide actions. Check git diff ProjectSettings. Restore:

```csharp
UnityEditor.PlayerSettings.SetPreloadedAssets(new[] {
    UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/InputSystem_Actions.inputactions")
});
```

<a id="gui-entitas-падает-при-внешней-правке-сущности"></a>

## Entitas GUI fails after external entity edits

Getting control 0 / NullReference through SearchTextField: the inspector may fail when composition changes during repaint. Clear selection/close the window, reenter Play, and check a clean console. If Components(N) stays empty without external edits, check style aliases: [third-party.md](third-party.md).

<a id="queuestateevent-виден-eval-но-не-игре"></a>

## QueueStateEvent is visible to eval but not gameplay

Without Unity focus, eval and Play see different device buffers. True for Keyboard.current in eval does not prove live input. Test IInputSource.ReadCommand in EditMode; verify networking through a server entity. The user checks real input in two windows.

<a id="восстановление-target-сцены-после-previewscene-обрушило-следующий-запуск-тестов"></a>

## Restoring target scene after PreviewScene crashes the next test run

2026-10-13: after `ClearTargetSceneForNewGameObjects`, `GetTargetSceneForNewGameObjects` returns the active scene, not an empty Scene. Restoring this fallback through `SetTargetSceneForNewGameObjects(previous)` pinned the temporary TestRunner scene. After it closed, the next run crashed before tests in `UnityScene::AddRootToScene` → `CreateBootstrapSceneTask.NewScene`.

`Tests/Infrastructure/PreviewObjectCreator` implements this rule; use it instead of copying the reflection. In `finally`, clear the target if the old target was the active scene. Restore only another valid loaded target from a nested scope. Objects must still be created directly in PreviewScene. Check by switching the active empty scene after scope and rerunning tests. TestRunner cannot create an Additive scene while Untitled is unsaved, and PreviewScene cannot be active. Test switching separately without saving the test scene.

<a id="счётчик-аллокаций-потока-всегда-ноль"></a>

## Thread allocation counter is always zero

**Symptom:** a zero-allocation test passes even for code that clearly allocates. **Cause:** in the Unity 6000.3.22f1 Editor (Mono), `GC.GetAllocatedBytesForCurrentThread()` returned 0 before and after 4096 `new byte[64]` (2026-10-25); `Recorder("GC.Alloc")` counted 4097 allocations. **Action:** count with `Tests/Infrastructure/AllocationCounter`; first prove the test fails on code that allocates.

<a id="test_status-показал-0-тестов-после-полного-прогона"></a>

## Test_status shows 0 tests after a full run

2026-10-07: `run_tests` without `--mode` ran EditMode (Console: Run finished 1761/1761), then empty PlayMode. test_status returned completed with total 0. Run `run_tests --mode EditMode`. Previous-suite results are in Console and `%USERPROFILE%/AppData/LocalLow/DefaultCompany/VoxTerra/TestResults.xml`.

<a id="save_all-открыл-модальное-save-scene"></a>

## Save_all opens a modal Save Scene dialog

2026-10-08: an agent camera preview left an Untitled scene. `save_all` opened “Save Scene” (save as), blocked the main thread, and `build`/status commands timed out after 30 s despite Responding = True. The user closed it; Gameplay returned. Before long operations, check `list_open_scenes`. Do not save Untitled; open the required scene through `EditorSceneManager.OpenScene`. Use PreviewScene for temporary diagnostics, not a new scene.

<a id="перезапуск-редактора-очистил-temp"></a>

## Editor restart cleared Temp

Unity clears `Temp/` on startup; bundle-check/preview scripts were lost. Keep agent work scripts/reports in `.claude/otherFiles/` (build check: `verify-build-content.cs`). Use `Temp/` only for disposable files.

<a id="completed-относится-к-прошлой-компиляции"></a>

## Completed refers to an earlier compilation

Unity may not have noticed the file yet; tests pass on the old DLL. Find the new type/method in compiled bytes:

```powershell
$bytes = [System.IO.File]::ReadAllBytes('Library/ScriptAssemblies/_Project.Tests.dll')
[System.Text.Encoding]::UTF8.GetString($bytes).Contains('MyNewTest')
```

False means the update is unconfirmed. Refresh, compile, then check again.

<a id="up_to_date-скрывает-ошибку-компиляции"></a>

## Up_to_date hides a compile error

A status command may report failed:false/errors:[] after an actual failure. Check _Project.Shared.dll LastWriteTime and `rg -n 'error CS' "$env:LOCALAPPDATA/Unity/Editor/Editor.log"`. The log holds the cause; an old DLL/console does not replace it.

<a id="время-сборки-shared-не-доказывает-работу-нового-генератора"></a>

## Shared build time does not prove a new generator ran

After replacing the generator DLL (`Tools/ReplicationGenerator/build.ps1`), Unity rebuilt Shared: `Library/Bee/artifacts/*.dag/_Project.Shared.dll` became newer than the generator DLL. `Library/ScriptAssemblies/_Project.Shared.dll` stayed old: only the new assembly header differed, so Unity did not copy it. Check compilation freshness through Bee artifacts; check generator behavior with its console check and replication tests.

<a id="временные-объекты-оказались-сохранены-в-сцене"></a>

## Temporary objects were saved in the scene

During diagnostics, SaveAssets wrote a temporary object into .unity without a separate SaveScene call. **Do not infer a universal API guarantee.** Check disk after Editor saves. Remove temporary objects, SaveScene, `rg '<name>' <scene>.unity`. ClearSceneDirtiness (internal/reflection) clears a flag; it does not fix the saved file.

<a id="тесты-ждут-save-gameplay-после-eval-диагностики"></a>

## Tests wait for Save Gameplay after eval diagnostics

2026-10-07: modal Save Gameplay blocked `SaveModifiedSceneTask`; main-thread timeout occurred at Pipeline Ready with a Responding process. Calling an NUnit fixture manually through eval bypasses Test Runner isolation. SetUp in parry-cosmetic-red creates regular GameObjects in the active scene; goblin-preview moves the body into Preview Scene through AddSingleGO only after assembly. DestroyImmediate does not guarantee clearing dirty state. Dirty state before/after was not measured, so the exact dialog source was unknown. After Save, Gameplay Git diff was clean and four standard roots were checked.

Create diagnostics directly in Preview Scene/with HideAndDontSave, or record `scene.isDirty` before/after. Moving to preview and finally cleanup alone do not prove isolation. Do not dismiss dialogs through general SaveAssets/SaveScene. Inspect in-memory changes first and save only agreed authoring work.

2026-10-11: confirmed source was eval with `Object.Instantiate` of player/goblin prefabs in the active scene followed by `DestroyImmediate`. The next `run_tests` twice waited for Save (Bootstrap). After “Don't Save”, the scene was clean (`scene.isDirty == false`). Measure prefabs only in `EditorSceneManager.NewPreviewScene()`.

<a id="capture_scene_view-записал-файл-в-assets"></a>

## Capture_scene_view writes inside Assets

save_path uses authoring root Assets: requesting F:/UnityProjects/VoxTerra/.claude/otherFiles/probe.png produced Assets/.claude/otherFiles/probe.png. Paths outside the project are rejected. Read savedPath, then remove the temporary file. Unity ignores dot folders, but the disk file remains.

<a id="внешняя-правка-открытой-unity-остановила-команды"></a>

## External edits to an open .unity block commands

Main thread operation timed out after 5000ms at status=ready: “The open scene(s) have been modified externally” dialog. Ready refers to the bridge. Use the Unity PID to list windows/read the dialog. Reload discards unsaved data and reads disk; Don't reload keeps memory, which may overwrite disk on the next SaveScene.

Edit open-scene fields through eval/set_serialized_field. Edit YAML only with the Editor closed.

<a id="после-сборки-сервера-редактор-остался-на-подцели-server"></a>

## Editor stays on Server subtarget after a server build

`_Project/Build Windows Dedicated Server` switches `EditorUserBuildSettings.standaloneBuildSubtarget` to Server and does not restore it. Editor compiles with `UNITY_SERVER`; Play lacks client composition (ClientEntityMirror, input, camera), `TryJoin` returns false, mirrors are not created. Check `-define:UNITY_SERVER` in `Library/Bee/artifacts/1900b0aE.dag/_Project.EntryPoint.rsp`. Fix: select Player through eval and call `CompilationPipeline.RequestScriptCompilation()`; `recompile` otherwise reports up_to_date.

<a id="дата-cubepgexe-не-обновилась-после-билда"></a>
<a id="дата-voxterraexe-не-обновилась-после-билда"></a>

## VoxTerra.exe date did not change after a build

Incremental builds do not rewrite the launcher. Evidence:
- [PlayerBuild] succeeded: <bytes> at Builds/VoxTerra.exe from report.summary;
- fresh Builds/VoxTerra_Data/Managed/_Project.Shared.dll;
- fresh Builds/VoxTerra_Data/globalgamemanagers.

Menu=true and an old exe date alone say nothing about new code.

<a id="правка-yaml-загруженного-ассета-пропала"></a>

## YAML edit to a loaded asset disappeared

2026-10-04: Werewolf.asset values were edited as text, then eval called SetDirty/SaveAssets; Editor overwrote them with its in-memory copy. Edit loaded assets through SerializedObject (`FindProperty(...)`, `ApplyModifiedPropertiesWithoutUndo`) and verify git diff. Changing a code default does not change a saved asset.

<a id="тест-прочитал-старый-asset"></a>

## A test reads an old .asset

AssetDatabase caches content; run_tests does not import external edits. First import/Refresh and compile, then **read the changed field through AssetDatabase**, then test. Completed alone does not prove freshness; see DLL checks above. The current Pipeline has no refresh_assets.

<a id="cli-сам-обновился-bridge-несовместим"></a>

## CLI updated itself and the bridge is incompatible

2026-09-28: beta.6→beta.8 with pipeline 0.5.0-exp.1, “package too old”. Run Unity pipeline upgrade from the project, then focus Unity for resolve. If it persists, find error CS: the old-package domain did not reload.

While bridge is unavailable, dotnet build _Project.EntryPoint.csproj/_Project.Tests.csproj checks our code. csproj files are fresh only after a Unity update and do not prove player import/linking.

Pipeline 0.8: data.result is an object; get_console_logs → console; entries at data.result.entries; level logType. Claude check .claude/tools/verify.sh must parse JSON.

<a id="default-объект-испортился-после-загрузки-ассета"></a>

## Default object changes after asset loading

2026-09-29: shared static DodgeDefinition.Default initialized a SerializeField; Unity wrote real asset data into it. Individual tests passed; the full run got statuses #9/#10.

Construct a new serializable value for each owner, e.g. `new DodgeDefinition()`. The former computed `Default` workaround avoided shared mutable state; the 2026-10-24 instance policy also removes optional static factory/default access.

<a id="долгая-команда-превысила-eval-таймаут"></a>

## Long command exceeds eval timeout

Direct eval waits 5 s; delayCall may never run in a background Editor. Start builds/bulk imports as a job with `unity command eval '...' --detach`; monitor `unity job status <id>`, then inspect report/files. A scheduled reply does not mean work started.

<a id="корень-косметики-уничтожен-раньше-dispose"></a>

## Cosmetic root is destroyed before Dispose

**Symptom:** MissingReferenceException in StaggerStars.Hide/Destroy/Service.Dispose on leaving Play. Unity already destroyed the separate scene root while Zenject is still disposing the service.

**Fix:** Hide/Destroy tolerate already destroyed Unity objects. Dispose releases remaining objects, shared mesh/material. Do not parent the root under a network body just to control destruction order.

**Check on 2026-10-02:** two lifecycle tests reproduced the error before the guard and passed after it. A real ExitPlay with active Stars / Seat / GroundWings after baseline Console seq 310 gave no new errors: errors 0, warnings 0. The earlier NullReferenceException ContextObserverBehaviour.OnDestroy belongs to Entitas VisualDebugging; it did not recur and is not the same StaggerStars error.

<a id="addressables-предупреждает-о-последней-сцене-при-stop-play"></a>

## Addressables warns about the last scene on Stop Play

Symptom on 2026-10-07, Addressables 4.0.1: Stop Play reports `Unloading the last loaded scene ... is not supported`. Stack starts at `EditorApplication.Internal_PlayModeStateChanged` and passes through `Addressables.PlayModeStateChangedCleanup` → `AddressablesImpl.Dispose`. Cause: Single transition replaced Bootstrap with addressable Gameplay; package cleanup tried to unload Unity's only scene.

Fix: keep Bootstrap as a regular startup scene without game assets. In Gameplay use `SceneContext._autoRun = false`. `GameplaySceneLoader` awaits additive loading, activates the loaded scene, then calls `SceneContext.Run()` and `Resolve<SceneKernel>().Initialize()`. Package/ISceneLoader can unload Gameplay while Bootstrap remains. Do not change the package or console filters.

Check on 2026-10-07: two consecutive Play → host → Stop Play cycles gave errors 0 / warnings 0 (nativeConsole seq 289→296 and 296→303). Gameplay is active and Initialize finished. Chunks, DebugUI, and player are in Gameplay; both connections run and rigs are ready. In a third Play after `ISceneLoader.UnloadAllAsync`, only Bootstrap is loaded/active; registry contains only its SceneContext. Stop Play also gives errors 0 / warnings 0.

<a id="диагностическое-чтение-player-bundles-загрязнило-следующий-play"></a>

## Diagnostic player-bundle reading pollutes the next Play

2026-10-07: a temporary Editor build check loaded player bundles and called `AssetBundle.Unload(false)`. Loaded ScriptableObjects stayed in memory; the next Play/domain reload produced `No script asset for ...` despite existing class files with matching names.

Check bundles outside Play. In `finally`, call `Unload(true)` only on bundles loaded by this check, including dependencies. For copies already left behind, leave Play, save changes, call `EditorUtility.UnloadUnusedAssetsImmediate()`, take a new baseline, then repeat Play. This diagnosis does not need mass ScriptableObject deletion or `UnloadAllAssetBundles`.

Check: earlier starts gave 28 and 20 warnings. After cleanup, another bundle read with `Unload(true)`, and new Play: errors 0 / warnings 0, compilationFailed false (Console seq 668→669).

<a id="после-сборки-сервера-игра-в-редакторе-не-стартует"></a>

## Game will not start in Editor after a server build

2026-10-17: Play loaded the scene without errors, but H/J did nothing; the scene container lacked client bindings. `BuildPipeline.BuildPlayer` with Server subtarget leaves `standaloneBuildSubtarget = Server`, enabling `UNITY_SERVER`; `GameplayInstaller` skips `ClientGameplayInstaller`. Fix: `PlayerBuild` restores the old subtarget in `finally` and requests script compilation. Check `EditorUserBuildSettings.standaloneBuildSubtarget` == Player after a server build. Build only through `PlayerBuild` (menu `_Project > Build Windows Dedicated Server` or `PlayerBuild.BuildWindowsServer()` in `eval_file --detach`). A direct custom-script `BuildPipeline.BuildPlayer` does not restore the subtarget; it broke Play again on 2026-10-18.

<a id="сборка-succeeded-с-проваленной-проверкой-каталога"></a>

## Build says Succeeded after catalog validation failed

2026-10-18: build report contained `Exception InvalidOperationException: Combat catalog validation failed`, but final result was Succeeded. Unity aborts a build from `IPreprocessBuildWithReport` only for `BuildFailedException`; other exceptions are logged while build continues. `CombatCatalogBuildCheck` converts validator rejection to `BuildFailedException`. New prebuild checks must do the same. Inspect report `errors`, not only `result`.
