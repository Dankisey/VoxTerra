---
paths: ["**/World/**/*.cs", "**/*Chunk*.cs", "**/*Voxel*.cs", "**/*Block*.cs"]
---

<a id="воксельный-слой-и-конвейер"></a>

# Voxel layer and pipeline

Generation determinism: [determinism.md](determinism.md).

<a id="прогрузка-замерла-кадры-идут"></a>

## Loading stops while frames continue

An exception cuts the frame pass short before later stages; the same state repeats every frame. Check the console first for a repeated stack trace, then the queues.

<a id="nativearraycopy-падает-на-нуле-элементов"></a>

## NativeArray.Copy fails with zero elements

dstIndex==length is invalid even for an empty source. Check length before Copy: otherwise the second empty index set (a normal chunk without water) stops the pipeline.

<a id="один-блок-постоянно-затенён"></a>

## One block stays shaded

AO reads diagonal/corner chunks; a missing neighbor returns stone. Meshing after only six face neighbors left false AO permanently. Wait for/invalidate **all 26** ChunkNeighbours. Mesh coverage remains radius minus one. Matching shadows on water/the bottom may come from one column corner.

<a id="рельеф-исчезает-вдали-и-возвращается-вблизи"></a>

## Terrain disappears far away and returns nearby

Wrong “underground” classification: a sparse grid misses a surface dip. Five points missed by up to 5 blocks with a margin of 4. The current grid uses step 8 + far edge, with a **16-block** margin. ChunkHoldingSurface_IsNeverCalledUnderground compares against the minimum of 1024 columns. Cache the minimum per column for eight layers; otherwise residency recalculation is expensive.

<a id="резкая-однопиксельная-тень"></a>

## Sharp one-pixel shadow

URP 17 enables a separate quality keyword. A shader with only _SHADOWS_SOFT selected a hard shadow instead of High. Every custom shadow shader lists:

`_SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH`.

Check Shaders/Lit.shader in the **installed URP**. PC_RPAsset bias was raised from 0.1/0.5 to **1/1**.

Diagnosis: compare frames with/without shadows from the same point. With the sun overhead, top faces must have no false shadow. Unequal RGB darkening with blue remaining means loss of white direct light; AO multiplies all channels equally.

**Bright seams inside terrain shadows:** `ApplyShadowBias` offsets separate flat faces along their different normals, opening edges in the shadow map. Chunk `ShadowCaster` uses `positionWS + _LightDirection * _ShadowBias.x`, preserving depth bias without normal bias. Do not reduce the shared pipeline bias to fix only terrain.

Check on 2026-10-26, Editor Vulkan, seed `-2074251921`, test pad height 72: camera `(31, 84, -15)` looking at `(39, 73, 0)`. Normal bias `1 → 0 → 1` removed/restored the seams. Original/fixed/original/fixed shader captures reproduced the result; both original captures were pixel-identical, as were both fixed captures. Corridor, reverse, and distant views were inspected; shader messages and new Console warnings/errors were empty. Evidence: `Logs/Codex/2026-10-26/shadow-*.png`. The user confirmed the fix on 2026-10-26. A Player build was not checked.

<a id="прямая-линия-тени-зависит-от-камеры"></a>

## A straight shadow line depends on the camera

A camera-dependent line may appear at a cascade boundary or beyond cascade range. With 4 cascades/50 m, old boundaries were about 6/15/27 m. Camera dependence alone does not prove a new line is a cascade seam.

Shadow hotkeys are no longer in the game (F4–F7 removed on 2026-10-17). Chunk shadows are always on (`ChunkViewPool`). Change cascade count, range, and map size in `PC_RPAsset` and check a build. Disabling shadows in the asset confirms their contribution. One cascade tests whether cascades are involved, but does not distinguish a seam from distant fallback. A single cascade jitters far away because its texels are large.

Accepted by visual review in a build: **2 cascades, 4096, 100 m**, Assets/Settings/PC_RPAsset.asset. After changes, check the far shadow edge with slow camera rotation.

<a id="далёкая-тёмная-полоса-на-мировом-z-от-0-до-1"></a>

## Distant dark strip on world Z from 0 to 1

Beyond the last cascade, `ComputeCascadeIndex` returns 4. The URP 17 fallback matrix with reversed-Z has only `m22 = 1`: `shadowCoord = (0, 0, worldZ, 0)`. In the strip `0 < worldZ < 1`, a raw sample passes the depth test and may return a false shadow from the atlas corner. Outside the strip it returns 1.

The one-parameter `GetMainLight(shadowCoord)` in chunk, water, and character shaders did not apply distance fade, so distant samples affected lighting. All three now use `GetMainLight(shadowCoord, positionWS, half4(1, 1, 1, 1))`. Stock `MainLightShadow` uses `GetMainLightShadowFade`; the white mask means no baked shadow.

Check: compare original/fixed/original shaders from one point, then move the camera. Final `shadowAttenuation` in the distant strip must be 1, while real nearby shadows remain. Reloading chunks and tuning cascades do not replace fading.

<a id="стор-меняется-во-время-mesh-job"></a>

## Store changes during a mesh job

ChunkStoreView reads shared native containers. Inserting/freeing a slot at the same time causes a native crash or InvalidOperationException. Change the store only when no scheduled mesh jobs are awaiting collection.

<a id="моб-скачет-в-стороны-возле-ступени"></a>

## Mob jumps sideways near a step

**Symptom:** the wolf's ECS position and root Transform moved together by 0.8999996 m; the body only followed them, even far from its pack. **Cause:** spawn checked only the center column. At home `(4.40872, 73, 8.90537548)`, radius 0.45 m left edge X=3.95872 inside block X=3, Y=73. Collision resolution for an initially occupied box selected another face outside the requested substep.

**Fix:** `GroundSpawnPlacement` checks the whole shape before creation. `MovementStep` correction is limited to the original and requested coordinates. Contract: [movement.md](../rules/movement.md#начальное-размещение). On recurrence, compare ECS, network root, and body, then check the initial box with `VoxelBox.IsBlocked`. Presentation smoothing cannot fix server penetration. Four `EmbeddedMovementTests` failed before the fix and pass after it. Accepted milestone: [M7](../docs/milestones-done.md#m7-мобы-и-ии).

<a id="моб-завис-у-угла-стены-в-подъёме"></a>

## Mob hangs at a wall corner while stepping up

**Symptom:** the path succeeds and direction changes, but `SteppingUp` keeps the old heading, `Grounded=false`, and the body does not move. **Cause:** `StepUpRules.TryContinue` held height based only on support at the next point, which could also intersect a wall. Gravity was skipped; horizontal movement kept the old direction.

**Fix:** after ledge search fails, carry over the edge requires a free full box and support. Do not reset every step-up with zero vertical speed: free landing uses this carry. The shared fix applies to mobs and predicted players. Reproduction and regressions: [locomotion log](../docs/locomotion-debug-log.md#зависание-у-угла-стены-m7).

<a id="летающее-существо-зависло-над-низиной"></a>

## Flying creature hangs above a hollow

**Symptom:** a bat turns, has a movement goal and `CanMove`, but `Direction = 0`; the path is empty and absent from debug view. **Cause:** ground search returned `StartNotStandable` when it found no support within 8 blocks below an airborne start. Repeated requests were being sent.

**Fix:** check `Path.Failure` and point count, not just the drawing. A flying request checks a free segment with the full box without support; obstacles and unknown chunks are not skipped. Current surface and local volume searches: [navigation.md](../rules/navigation.md#полёт). Accepted milestone results: [M7](../docs/milestones-done.md#m7-мобы-и-ии).

<a id="неплавающий-моб-застрял-на-дне"></a>

## Non-swimming mob gets stuck on the bottom

**Symptom:** a troll lured into water deeper than its height stands on the bottom. Ctrl+F2 says “Look For A Way”; path `Unreachable`, 1 point, 1 cell. **Cause:** the graph uses a reference body that swims. The underwater bottom cell is a separate region with no transitions. Corridor search started at the feet on the bottom and correctly returned NoRoute after one region; detailed search toward the goal never ran.

**Fix:** project corridor endpoints onto the surface of the same column using the graph reference body (`PathCorridorSearch.Find`, [navigation.md](../rules/navigation.md#граф-связности)). Regression: `TrollBodyTests.TrollPath_WithTheGraph_LeadsOutOfWaterFromTheBottom` failed before the fix and passes after it.

<a id="свободных-слотов-не-осталось"></a>

## No free slots remain

The resident area exceeds ChunkSlotCapacity; caves add non-uniform layers. Measure FreeSlotCount after loading settles, account for unload radius, then increase capacity.
