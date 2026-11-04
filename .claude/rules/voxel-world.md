---
paths: ["**/World/**", "**/ChunkCache/**", "**/*Chunk*.cs", "**/*Voxel*.cs", "**/*Block*.cs", "Assets/_Project/Art/Shaders/Chunk*", "Assets/_Project/Art/Materials/Chunk.mat*", "Assets/_Project/Art/Materials/Water.mat*", "Assets/Settings/PC_RPAsset.asset*", "Assets/_Project/Art/Shaders/Water*"]
---

<a id="воксельный-мир"></a>

# Voxel world

Pitfalls: `.claude/pitfalls/voxel-world.md` and `.claude/pitfalls/determinism.md`. Decisions: `.claude/decisions/world.md`. Movement: `movement.md`.

<a id="размеры-и-координаты"></a>

## Sizes and coordinates

- Sizes and format: `WorldConstants`. Radii, budgets, and materials: `WorldSettings`.
- Terrain uses separate server `TerrainSettings` and broadcast `TerrainParams`. Sea level, height, amplitude, and cave bounds are absolute, not derived from world height: raising the ceiling does not change existing blocks.

| Parameter | Value |
|---|---|
| Block | 1 unit = 1 m |
| Chunk | 32³ = 32 768 blocks |
| World Y | `[0, 256)`, 8 chunk layers; expands upward |
| Palette | 4 bits, up to 16 types, 16 KB per non-uniform chunk |
| Default sea level | 64 |
| Client / server radius | 8 / 2 chunks |
| Unload hysteresis | +2 chunks to each center's radius |
| Frame budget | 8 generations / 4 mesh builds / 2 mesh unloads / 2 path-graph builds |

- A block is `int3`, Y up. Chunk: `world >> CHUNK_SIZE_SHIFT`; local coordinate: `world & CHUNK_SIZE_MASK`. Division rounds toward zero and is wrong for negative coordinates.
- The side length stays a power of two. Update shift and mask when changing it.
- Index: `(y * CHUNK_SIZE + z) * CHUNK_SIZE + x`; X is contiguous in memory.
- Character `Position` is at the feet; build its AABB upward.

<a id="хранение-и-запросы"></a>

## Storage and queries

- Voxels use a native cache in `ChunkStore`, the exception to ECS state storage. `NativeArray` in a component is forbidden: the component pool reuses its reference.
- One `ChunkStore` per world; host client and server share it. The process currently has one world. Future host delta application must be idempotent.
- Fixed slot pool and a coordinate → slot `NativeHashMap`, no nested native containers. A uniform chunk is one byte in a separate map, without a slot.
- `IWorld.GetBlock` is total: non-resident chunks and space below the world return `Stone`; above the world returns `Air`.
- Simulation radius is strictly smaller than visual radius, so the player cannot reach non-resident stone.
- `IsSolid` and `IsOpaque` are separate `BlockType` tables, `NativeArray<bool>` for jobs. Water is neither solid nor opaque; face culling checks neighbor opacity. `Updraft` (6) is a glider updraft: non-solid, non-opaque, not drawn by the mesher, and treated as air for water faces.
- Normal network traffic sends the seed, version, terrain parameters, and future deltas, not base terrain. Server disk and client cache store only deltas.
- Required generation fallback: server chunk hash, client comparison, and a full chunk on mismatch. Not implemented yet; status: `.claude/docs/debts.md`.

- BlockType IDs are persistent palette/delta values. Keep existing numbers and append new types.

<a id="генерация"></a>

## Generation

- Must be bit-identical on every platform and in every build.
- Burst: `[BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.High)]`, no fast-math/FMA.
- Allowed: integer hash, `+ - * /`, `sqrt`, `lerp`. Forbidden: `sin` / `cos` / `pow` / `exp`, `rsqrt`, and fast approximations. Normalize explicitly through `sqrt`, not `math.normalize`.
- Noise: `Unity.Mathematics.noise.snoise` with custom octaves. `UnityEngine.Random` / `System.Random` are forbidden. Combine seed and coordinates through an integer hash; do not add the seed to a coordinate.
- Managed scheduler `IChunkGenerator.Schedule` selects a struct job. No interface dispatch inside Burst.
- Surface height (`TerrainShape`) and the base block at a position (`TerrainBlockPicker`) are shared readonly value calculators for spawn queries and generation jobs, preserving Burst compatibility and identical output. Player spawn (`SpawnPointFinder`) asks them without generating chunks: the body stands at a block center on the highest column under its footprint, and a column without solid-free room up to the body height is skipped (`SpawnPointFinderTests` check against generated chunks). Mobs then also pass `GroundSpawnPlacement` against resident blocks. `BlockProperties` owns immutable block metadata; `BlockPropertyTables` owns its native tables, shared by `WorldService` and its jobs. Serialized-data query calculators remain ordinary value objects.
- Send `GENERATOR_VERSION` with the seed. A mismatch disconnects with a clear error. The server assigns the seed at Started, before any client, because player spawn needs surface height. Only the server reads `TerrainSettings`; clients use `WorldSeedMessage` parameters and generate no chunks before it. A `TerrainParams` field missing from the serializer arrives as zero and silently gives another world.
- Debug `TestCourse`: `TerrainParams.TestCourse` (0/1) is sent with other parameters. At 1, `TerrainShape.SurfaceHeight` puts a flat platform near the origin along +X, at the surface height of (0, 0), with walls +1/+2/+3/+6/+14/+10 blocks tall. The +6 wall face recedes one block at Z ≥ 1 (a ledge when moving sideways). Before the +10 wall, an overhang hangs 6 blocks above the platform: too high to jump to, reachable only by climbing; one block deep at Z < 0, two at Z ≥ 0. The generation job places it separately (`TestCourse.IsOverhangBlock`), as it does the swimming pool: x 10…29, z −12…−8, 4-block water depth level with the platform, stone floor (`TestCourse.IsPoolWater`/`IsPoolFloor`). The `Updraft` column (`TestCourse.IsUpdraft`) behind the platform spans x 26…40, z 14…28, ground to 40 blocks above the platform, replacing only air. Dry jump trench: x 46…47, z 8…12, depth 4 blocks; takeoff/landing cells x 45.5/48.5, two empty blocks between them. Integers only; generator version 8. Enabled in `TerrainSettings.asset` for checks. At 0, terrain and the golden hash stay unchanged.
- Test generator changes with the golden hash of a fixed chunk. Run the job with `Run` in edit-mode tests, without the scheduler.

- Bump GENERATOR_VERSION when algorithm output changes. Changing broadcast TerrainParams alone does not bump it.

<a id="меши-и-материалы"></a>

## Meshes and materials

- Pure mesher: `Shared/World/Meshing/`; `ChunkStoreView` and coordinates → vertices and indices.
- `Mesh`, objects, and materials live in `Client/World/`. Send results through `IChunkMeshSink`. The installer selects the server implementation through `UNITY_SERVER` before networking starts.
- The mesher does not need strict floats: geometry is not part of simulation.
- Query neighboring blocks in world coordinates. Meshing waits for all 26 neighbors: 6 faces, 12 edges, 8 corners, needed for faces and AO.
- Vertex: position, normal, `Color32`; block color multiplied by AO. Channel A = 0, reserved for a future texture-layer index.
- AO from three vertex neighbors: `{0.40, 0.55, 0.75, 1.00}`. Diagonal: `flip = ao[0] + ao[2] > ao[1] + ao[3]`.
- Indices: `IndexFormat.UInt32`. Chunk bounds are known and set manually with `MeshUpdateFlags.DontRecalculateBounds`.
- Updraft has no mesh. Client `UpdraftStreakEmitter` checks random blocks near the camera each frame (5000 per second, ±40 horizontally, ±24 vertically; `WorldSettings.Updraft`). In updraft blocks it emits light upward streaks (12 m/s, like glider lift; 1.2 s), using the Area material. Randomness uses its own counter through `IntegerHash`.
- Two submeshes/materials from `WorldSettings`: opaque `Chunk.mat` / `ChunkVertexColor.shader` and transparent `Water.mat` / `ChunkWaterVertexColor.shader`. Both read vertex color.
- Soft shadow variants: `_SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH`; compare with `Lit.shader` in installed URP.
- Chunk and water shaders get main light through `GetMainLight(shadowCoord, positionWS, half4(1, 1, 1, 1))`, so URP applies shadow distance fade. The one-argument call reads only raw realtime shadow; distant fallback is in world pitfalls.
- Accepted `PC_RPAsset.asset` settings: shadow depth/normal bias `1/1`, 2 cascades, map 4096, distance 100 m. Shadow diagnostics: world pitfalls.
- Chunk `ShadowCaster` applies depth bias only. Normal bias separates adjoining voxel faces in the shadow map and leaks light through their edges; keep the pipeline settings unchanged.

- IChunkMeshSink borrows caller-owned buffers: copy needed data before returning. ChunkMeshBuilder keeps both submeshes so pooled renderers retain their material layout.

<a id="конвейер-и-память"></a>

## Pipeline and memory

- `WorldService` is a frame `ITickable` at order −100. Simulation only reads `IWorld`, with no knowledge of slots, palette, or jobs.
- Recalculate resident chunks when any center changes chunk. Load underground data at full radius, meshes at a smaller radius.
- Chunk stage is an explicit enum, not tag combinations.
- Call `Complete()` only after `IsCompleted`. Change storage only when no meshing job is running: jobs read the same containers.
- Containers surviving a frame use `Allocator.Persistent`, not `TempJob` with its 4-frame limit.
- Never unload a chunk used by a job. One place releases slots. Unload radius is strictly greater than residency radius.
- The third pipeline part is `ChunkPathGraphPipeline`: a Burst job builds each chunk's path connectivity graph ([navigation.md](navigation.md)), only for `NeedsPathGraph` requests (`PlayerResidencySource` center on a running server) and only with all 26 neighbors resident. The outer server-radius ring has no graph. Include these jobs in storage mutation safety checks. Do not unload busy chunks; unloading removes the chunk from the graph. Block edits (M13) must rebuild that chunk's graph and its neighbors.
- Native-container owners implement `IDisposable` and bind with `BindInterfacesAndSelfTo<T>().AsSingle()`.
- The world belongs to the session: `SceneContext`, not `ProjectContext`.
- Disposal check: three consecutive Play mode starts/stops without `A Native Collection has not been disposed`, including domain reload disabled.

- Abandoning a job discards its result, but its buffer stays owned until the job completes.

- Visual residency follows the camera so zoom cannot expose its edge. Keep chunk objects pooled to avoid movement-time GC. Residency is square and full-height: uniform layers are cheap and circular borders look uneven. Clear the surface-column cache in batches instead of doing LRU work on each read.

<a id="столкновения"></a>

## Collisions

- World grid: AABB. Entity against entity: capsule. Sizes, substeps, fixed Y/X/Z order, and ground probe: `movement.md`.
- No chunk mesh colliders on client or server. Collisions and block-selection rays use voxel data.
