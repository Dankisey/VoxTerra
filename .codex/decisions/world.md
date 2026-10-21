<a id="воксельный-мир"></a>

# Voxel world

<a id="генерация-сеть-и-диск"></a>

## Generation, network, and disk

Client and server generate the base world from a seed using the same code. Network and disk store deltas. The shared world allows destruction; building belongs on a personal island. Lower traffic/storage costs require bit-identical generation.

Required fallback: generator version and server chunk hash; a mismatch requests the full chunk. **This exchange is not implemented yet.** Full chunks sent on mismatch do not become the storage format.

Allowed: integer hash, + - * /, sqrt, lerp. Forbidden: sin/cos/pow/exp/rsqrt. math.normalize may contain rsqrt; compute length explicitly with sqrt. Burst uses FloatMode.Strict without fast-math: FMA changes a*b+c rounding.

Noise uses Unity.Mathematics.noise.snoise with custom octave accumulation. FastNoiseLite fit the algorithm but shipped as a class without an asmdef and could not be passed into a Burst job. Cost: no cellular/voronoi or domain warp; write/port these separately for M14 biomes.

<a id="размеры-и-хранение"></a>

## Dimensions and storage

Block = 1 unit = 1 m; chunk 32³ = 32 768 voxels; height 256 blocks / 8 layers; sea level 64. A cube has equal cost along each axis. Empty sky/uniform stone is not meshed. A side of 32 instead of 16 cuts object count at the same range by eight times.

The height limit can grow: sea level, base height, amplitude, and caves use absolute values, not fractions of the limit. Raising it does not change existing blocks. Art voxels are independent of the world's meter grid.

ChunkStore owns the native pool; voxels are not components. This is an explicit exception: terrain is a seed cache, and NativeArray in a reused component breaks snapshots/Dispose. Bind an IDisposable service with BindInterfacesAndSelfTo. M13 deltas are game state.

A non-uniform chunk uses a palette of up to 16 types and 4-bit indices: 16 KB instead of 32 KB. Shift/mask decoding costs less than the extra memory. Variable 1/2/4/8 packing was rejected because it needs four paths and repacking. One packing format is tested at every position.

**Revision 2026-08-24:** one world per process → **one store per world**. Host shares the client/server store within a world. Islands will need a world/pipeline registry with a shared budget. Host deltas are idempotent: both the local server and the network may deliver them.

<a id="конвейер"></a>

## Pipeline

WorldService runs in Zenject's frame pass; simulation reads IWorld. It is a job graph with frame budgets, stage enums, and native slots. Managed ECS offers no benefit here. Cost: a separate lifecycle that must not become a manager for the whole game.

The pure mesher lives in Shared/World/Meshing; Mesh, objects, and materials live in Client/World. Tests originally saw only Shared. **Tests now also reference Client and Editor**, but the pure-data boundary remains. Cost: an unused mesher in a headless build.

IChunkMeshSink receives the result: ChunkViewPool or NullChunkMeshSink. GameplayInstaller chooses by UNITY_SERVER. Connection state is unsuitable: the world initializes before networking.

<a id="столкновения"></a>

## Collisions

Replay does not use Rigidbody, CharacterController, or Physics.Simulate. PhysX cannot be restored to a past tick; its solver/contact order is not reproducible.

Entities collide as capsules; the grid uses AABB. Player: 0.8 × 1.9375 × 0.8 m; the old 2.0 m height was replaced on 2026-08-29. Axis-based resolution against cubes is simpler than a capsule. Radius defines both the capsule and AABB half-width. A width below one block leaves clearance in a meter-wide passage.

A substep must not exceed one block: at 30 Hz, a fall may cover 1.67 m per tick. Unity colliders are allowed outside replay; chunk mesh colliders are not built. Block raycasts read the grid and need no rebuild after destruction.

Position means feet. Ground support uses a downward probe of 0.02 m. A stationary body does not collide with the floor through movement, so a flag from movement results would flicker every other tick. Cost: 1–4 voxel reads.

GetBlock is total: nonresident chunk/below the world → Stone; above the world → Air. Air would let bodies fall through; a separate wait flag would add state. The invisible boundary lies beyond reach of the smaller simulation radius.

<a id="вода-и-рендер"></a>

## Water and rendering

Water fills from the block above the surface through sea level inclusive. It does not fill all air below sea level: finding cave exits is not local to a chunk. Dry caves below sea level are accepted. Water is not solid. Player and mob swimming: [movement.md](../rules/movement.md#плавание). Non-swimming mobs walk on the bottom.

Chunk ShaderLab reads vertex color and has UniversalForward/ShadowCaster/DepthOnly passes. Stock URP does not read vertex color; Shader Graph would make this simple diff harder. **Revisit for:** a texture array or complex lighting. Channel A is reserved for the layer index.

Native memory, AO neighbors, and shadows: [voxel-world.md](../pitfalls/voxel-world.md).
