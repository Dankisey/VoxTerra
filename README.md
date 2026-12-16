# VoxTerra

**A co-op action RPG in a procedurally generated voxel world.** Explore caves, climb cliffs, glide across valleys and fight in real time with a katana or a bow. I’m building VoxTerra for small groups of friends on Windows, with one player hosting the world.

![A troll and goblins above a lake in the streamed voxel world](Media/lakeside.png)

*The game in Unity Play Mode, world seed `-2074251921`. The landscape and encounter shots use a repositioned game camera.*

[Play locally](#play-locally) · [Architecture](#architecture) · [Engineering decisions](#engineering-decisions) · [Tests](#tests)

## From character creation to combat

| Character editor | A wolf pack closes in |
| --- | --- |
| [![Lizardfolk character with horns and selectable colors](Media/character-editor.png)](Media/character-editor.png) | [![The same Lizardfolk character surrounded by wolves](Media/wolf-pack.png)](Media/wolf-pack.png) |
| Choose a race, body details and colors. The server validates the selection before spawning the character. | Wolves can surround a player together. A shared attack budget controls how many can commit to an attack. |

The playable prototype includes hosting and joining sessions, character customization, terrain streaming, traversal and combat. Persistent worlds, block editing and building on personal islands are planned.

## Play locally

1. Check out the repository with Git LFS and run `git lfs pull` to fetch the binary assets.
2. Open the repository root in [Unity 6000.3.22f1](ProjectSettings/ProjectVersion.txt). Let Unity finish importing packages and assets.
3. Open [Bootstrap](Assets/_Project/Scenes/Bootstrap.unity), enter Play Mode and choose **Play**. Enter a seed or leave it blank, then select **Start**. Confirm your character with **Done**. You can open the session to friends from the pause menu.

For a two-window session, build a Windows player with `_Project → Build Windows Player`. Run each command in a separate terminal from the repository root. Wait for the host to start before launching the second instance. Separate [profile numbers](Assets/_Project/Code/Client/Meta/Profile/ProfileFileLocator.cs) give each player a distinct identity.

```powershell
.\Builds\VoxTerra.exe -host -profile 1 -port 7770 -seed 42
.\Builds\VoxTerra.exe -connect 127.0.0.1 -profile 2 -port 7770
```

## Architecture

I use **Entitas** for simulation, **FishNet** for networking and **URP** for rendering. The server advances gameplay at [30 ticks per second](Assets/_Project/Prefabs/NetworkManager.prefab). Rendering runs independently. The local player can move immediately while the server processes the input.

```mermaid
flowchart LR
    Input[Local input] --> Prediction[Owner prediction]
    Input -->|Input commands| Server[Server simulation]
    Server -->|Reconcile snapshot| Prediction
    Server -->|Component changes and transforms| Observers[Remote entities]
    Prediction --> View[Client presentation]
    Observers --> View
    Server -->|World seed| Terrain[Local terrain generation]
    Terrain --> View
```

[EntryPoint](Assets/_Project/Code/EntryPoint) wires the session together through Extenject. [Client](Assets/_Project/Code/Client) and [Server](Assets/_Project/Code/Server) both depend on [Shared](Assets/_Project/Code/Shared). Assembly definitions keep those dependencies one-way. Inside Shared, gameplay systems operate on component data. Network bridges translate between that data and FishNet.

The [simulation order](Assets/_Project/Code/Shared/Gameplay/Features/SimulationFeatureOrder.cs) makes dependencies visible. For example, movement runs before combat actions, combat effects run before health updates, and mob perception runs after health changes.

## Engineering decisions

### One player step for prediction and replay

I use the same [player simulation step](Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerSimulationStep.cs) on the server and the owning client. When a correction arrives, the client restores the server state and replays its pending inputs. A bow draw has to survive that replay just as reliably as a jump.

[Movement](Assets/_Project/Code/Shared/Gameplay/Features/Movement/MovementStep.cs) tests an axis-aligned box against voxel data in short substeps. This lets replay query terrain directly, even when the client has yet to build a mesh for that chunk.

### Different network paths for different data

| Data | How it travels |
| --- | --- |
| Local character | [PlayerNetworkBridge](Assets/_Project/Code/Shared/Net/Bridges/PlayerNetworkBridge.cs) sends input and receives corrections. |
| Observed entities | [EntityReplicator](Assets/_Project/Code/Shared/Net/Replication/EntityReplicator.cs) sends an initial set of replicated components, then changes and removals. `NetworkTransform` carries position and rotation. |
| Identity and events | A `NetworkId` SyncVar carries the stable server ID. One-time events such as a [parry](Assets/_Project/Code/Shared/Net/Messages/CombatParryMessage.cs) use separate messages. |

I generate the component codecs at compile time. The [join check](Assets/_Project/Code/Server/Net/Session/JoinJudge.cs) compares the build version, replication schema fingerprint and combat content hash before admitting a player. This catches mismatches even when both builds can decode the same packet but disagree on what an ability does.

### What the player saw when a hit landed

A movement capsule is useful for keeping actors apart. It is a poor target for a headshot. I keep [combat hitboxes](Assets/_Project/Code/Shared/Combat/Hitboxes/BodyHitbox.cs) separate and record their poses by tick. The server can check an attack against [up to 15 ticks of history](Assets/_Project/Code/Shared/Combat/Hitboxes/CombatHistory.cs), including whether the target was invulnerable at that moment.

### Streaming a shared world from a seed

The server sends the seed. Each client generates the base terrain locally from world coordinates. [Burst jobs](Assets/_Project/Code/Shared/World/Generation/TerrainGenerationJob.cs) fill voxel buffers, the [streaming pipeline](Assets/_Project/Code/Shared/World/Streaming/ChunkGenerationPipeline.cs) manages pending work, and [ChunkStore](Assets/_Project/Code/Shared/World/Chunks/ChunkStore.cs) owns the native memory. This saves bandwidth at the cost of making reproducible generation part of the network contract.

### Creatures on uneven ground

A route through a narrow gap may work for a goblin and fail for a troll. [Voxel pathfinding](Assets/_Project/Code/Shared/Navigation/PathSearchJob.cs) accounts for body size and movement capabilities. The [pack system](Assets/_Project/Code/Shared/Gameplay/Features/Pack/Systems/AssignPackAttackPermissionsSystem.cs) assigns attack turns in a stable order.

On the client, one [pose composer](Assets/_Project/Code/Client/Presentation/Characters/Poses/PoseComposer.cs) combines procedural movement and action layers. Feet can stay planted on different blocks while the upper body aims or attacks. Humanoids and creatures share this pipeline without a library of animation clips.

## Tests

Run the [Edit Mode suite](Assets/_Project/Code/Tests) in Unity Test Runner. These tests cover the boundaries where a small change can alter gameplay across machines.

| Test | What it checks |
| --- | --- |
| [Terrain generation](Assets/_Project/Code/Tests/World/TerrainGenerationTests.cs) | Identical seeds reproduce the same bytes and match a reference hash. |
| [Player replay](Assets/_Project/Code/Tests/Movement/PlayerSimulationStepTests.cs) | Replaying a bow action preserves charge, release and recharge. |
| [Replication codecs](Assets/_Project/Code/Tests/Net/GeneratedReplicationCodecTests.cs) | Generated serializers match recorded bytes and read every field back. |
| [Combat history](Assets/_Project/Code/Tests/Combat/CombatHistoryTests.cs) | Rewind preserves past poses and rejects stale or repeated claims. |
| [Procedural poses](Assets/_Project/Code/Tests/Characters/HumanoidPoseReferenceTests.cs) | Sampled poses match recorded reference scenarios. |
