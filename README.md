# VoxTerra

VoxTerra is a **co-op action RPG prototype** built in Unity for Windows. The current build runs multiplayer sessions hosted by one of the players. Each client generates the voxel terrain from a shared seed, and the host runs the simulation.

Players can customize a character, move through the streamed world and fight AI-controlled enemies. Combat currently uses two starter weapons, a katana and a bow. There is no loot or inventory system yet, and world state is lost when the host ends the session.

![A troll and goblins above a lake in the streamed voxel world](Media/lakeside.png)

*Goblin camp beside a lake, captured in Unity Play Mode with seed `-2074251921`. The camp and wolf pack screenshots use a repositioned game camera.*

[Screenshots](#screenshots) · [Architecture](#architecture) · [Engineering decisions](#engineering-decisions)

## Screenshots

| Character editor | Wolf pack encounter |
| --- | --- |
| [![Lizardfolk character with horns and selectable colors](Media/character-editor.png)](Media/character-editor.png) | [![The same Lizardfolk character surrounded by wolves](Media/wolf-pack.png)](Media/wolf-pack.png) |
| The editor shows a Lizardfolk character. The server validates the selected parts and colors before spawning the player. | Several wolves approach the same player. A shared attack budget limits how many can attack at once. |

## Architecture

VoxTerra uses a **listen server**. The host runs both the authoritative simulation and a local client in one process. The diagram shows how a remote client exchanges data with the host.

```mermaid
flowchart LR
    subgraph Client[Remote client]
        Input[Local input] --> Prediction[Predicted player]
        Prediction --> View[URP presentation]
        Observers[Remote actors] --> View
        Terrain[Local voxel data] --> Mesh[Chunk meshes]
        Mesh --> View
        Terrain --> Prediction
    end
    subgraph Host[Server]
        Step[Player step] --> ECS[Entitas simulation]
        World[Server voxel data] --> Step
        World --> ECS
    end
    Input -->|Tick commands| Step
    Step -->|Reconciliation| Prediction
    ECS -->|Components and transforms| Observers
    World -->|Seed and terrain settings| Terrain
```

### Code boundaries

I split the runtime into four Unity assemblies. Both sides need the same rules for moving through the world, but only the server can decide whether an attack deals damage.

| Assembly | Responsibility |
| --- | --- |
| [Shared](Assets/_Project/Code/Shared) | Entitas components and systems, the player simulation step, combat rules, navigation and voxel generation. A separate [network layer](Assets/_Project/Code/Shared/Net) adapts shared state to FishNet. |
| [Server](Assets/_Project/Code/Server) | Connection approval, player and mob spawning, world streaming around connected players and synchronization with clients. |
| [Client](Assets/_Project/Code/Client) | Device input, menus, local profiles, chunk rendering, procedural animation and combat feedback. |
| [EntryPoint](Assets/_Project/Code/EntryPoint) | Extenject registrations, content loading, scene lifetimes and the connection between the network clock and simulation. |

The assembly definitions let Client and Server reference Shared independently. Shared cannot reference either side. This puts the player step in a place where both prediction and server simulation can call it without pulling in a camera, an input device or a server session.

### Session lifetime

[Bootstrap](Assets/_Project/Code/EntryPoint/Content/ContentStartup.cs) loads configuration and the network manager through Addressables. They stay alive across sessions. Each host or join attempt gets a separate [Gameplay scene](Assets/_Project/Code/EntryPoint/Session/GameplaySceneLoader.cs) with its own dependency container. The scene initializes before networking starts, so its handlers are ready when the first messages arrive.

The [server handshake](Assets/_Project/Code/Server/Net/Session/JoinJudge.cs) checks the build version, replication schema and combat content hash. The last two checks catch different problems. Two builds might agree on how to decode a bow action but disagree on how long it takes to charge.

When a session ends, the [session coordinator](Assets/_Project/Code/EntryPoint/Session/SessionCoordinator.cs) stops networking and unloads Gameplay. The next world gets a fresh simulation and chunk cache. The local profile survives the transition.

### One server tick

FishNet drives the game at [30 ticks per second](Assets/_Project/Code/Shared/EntitasCore/SimulationTime.cs). After player movement, the [network clock](Assets/_Project/Code/EntryPoint/NetworkSimulationClock.cs) runs the server's Entitas systems. Rendering has its own frame rate.

[System order](Assets/_Project/Code/Shared/Gameplay/Features/SimulationFeatureOrder.cs) determines which changes are visible within a tick. A melee strike illustrates why the order matters.

1. Movement updates actor positions. The [combat systems](Assets/_Project/Code/Shared/Gameplay/Features/CombatAction/CombatActionFeature.cs) resolve hitboxes and record poses before processing active attacks.
2. A successful strike can produce a damage request. The [health systems](Assets/_Project/Code/Shared/Gameplay/Features/Health/HealthFeature.cs) check PvP rules, parries and invulnerability before applying damage and marking deaths.
3. Mob perception and behavior run after health updates. They can react to a target dying in the same tick.
4. [GameplayBootstrap](Assets/_Project/Code/EntryPoint/GameplayBootstrap.cs) places network synchronization after the simulation features. The [ECS runner](Assets/_Project/Code/Shared/EntitasCore/ECSRunner.cs) then runs cleanup.

This keeps damage handling in one place. A projectile, a melee strike and a periodic status effect can all request damage without each implementing its own defense checks.

## Engineering decisions

[Prediction](#prediction-under-uneven-packet-delivery) · [Replication](#replicating-component-changes) · [Combat](#combat-timing-and-hit-detection) · [Terrain](#voxel-storage-and-streaming) · [AI and animation](#navigation-and-procedural-animation)

### Prediction under uneven packet delivery

The owner runs [PlayerSimulationStep](Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerSimulationStep.cs) immediately. The server runs the same code with validated input. When the client receives a correction, it restores the authoritative state and replays pending commands. The state includes ongoing actions, so a correction in the middle of drawing a bow also restores the charge.

Packet delivery does not line up neatly with simulation ticks. FishNet can deliver zero, one or two commands for a remote player in a single tick. I separate receiving input from advancing the character in [RemoteStepInputPicker](Assets/_Project/Code/Shared/Net/Input/RemoteStepInputPicker.cs).

- With no new command, the server [carries over movement, aim and held buttons](Assets/_Project/Code/Shared/Net/Input/LastKnownInput.cs). It clears one-time presses so a missing packet cannot turn a single press into two.
- With two fresh commands, the server advances the character once and carries the second command's button presses into the next step. A burst of packets cannot give a player extra movement steps.

Replay also needs repeatable random choices. [DeterministicRandom](Assets/_Project/Code/Shared/Randomness/DeterministicRandom.cs) derives each roll from the world seed, stream, subject, tick and roll number. An unrelated roll elsewhere cannot shift the result by advancing a global random sequence.

### Replicating component changes

I use a Roslyn [source generator](Tools/ReplicationGenerator) to create read and write methods for components marked `[Replicated]`. This avoids reflection during a tick and keeps the wire format tied to the component definitions.

| Data | Delivery and ownership |
| --- | --- |
| Predicted player state | [PlayerNetworkBridge](Assets/_Project/Code/Shared/Net/Bridges/PlayerNetworkBridge.cs) exchanges input and reconciliation snapshots. The owner skips ordinary component updates for fields restored by reconciliation. |
| Observable state | [EntityReplicator](Assets/_Project/Code/Shared/Net/Replication/EntityReplicator.cs) sends a baseline to new observers, followed by changed components and explicit removals. |
| Spatial state | `NetworkTransform` carries position and rotation for remote actors. |
| Identity | A FishNet `SyncVar` carries the server-assigned `NetworkId` used to identify an actor across systems. |
| One-time events | A [parry message](Assets/_Project/Code/Shared/Net/Messages/CombatParryMessage.cs) delivers an event that should only play once. |

The [change tracker](Assets/_Project/Code/Shared/Net/Replication/ReplicatedEntityTracker.cs) compares serialized bytes with the last value sent. If a component changes and returns to its previous value within one tick, the tracker skips the update. Keeping those bytes takes memory per entity, but also gives a late observer a baseline consistent with the next batch of changes.

On the host, the local client reads the server entity directly. FishNet excludes the server from the replication RPCs so it cannot apply an older copy of its own state. On a remote client, the [list of predicted components](Assets/_Project/Code/Shared/Net/Prediction/OwnerPredictedComponents.cs) comes from the same code that restores player state. This keeps replication and reconciliation from competing to write the same fields.

### Combat timing and hit detection

A [combat action](Assets/_Project/Code/Shared/Combat/Definitions/CombatActionDefinition.cs) defines windup, active, recovery and finish durations in ticks. It also describes how pressing, holding and releasing input affect the action. This lets a charged bow shot and a melee combo use the same timing model.

For a melee attack, the relevant moment is when the strike becomes active. The server looks up the target's pose and defenses for that tick in [combat history](Assets/_Project/Code/Shared/Combat/Hitboxes/CombatHistory.cs). Rewind is limited to 15 ticks, or half a second at 30 Hz. Separate [head and torso hitboxes](Assets/_Project/Code/Shared/Combat/Hitboxes/BodyHitbox.cs) let the server distinguish hit locations independently of the capsule used to separate actors.

For a bow shot, the owner can see an arrow before the server replies. The [client](Assets/_Project/Code/Client/Presentation/Combat/Projectiles/ProjectilePresentationService.cs) matches the visual to the server response using the shooter's ID and a [prediction key](Assets/_Project/Code/Shared/Gameplay/Features/Projectile/ProjectilePredictionKey.cs) derived from the action instance and projectile number. Replaying the input does not spawn a second visual. Hit detection and damage stay on the server.

### Voxel storage and streaming

The [server](Assets/_Project/Code/Server/Net/WorldSeedBroadcaster.cs) sends the seed, generator version and terrain parameters. Each machine generates base terrain from world coordinates using [Burst jobs](Assets/_Project/Code/Shared/World/Generation/TerrainGenerationJob.cs) with strict floating-point settings. This saves network traffic but makes agreement between generators essential. The current build has no per-chunk hash comparison or recovery path for mismatched terrain.

A [32 × 32 × 32 chunk](Assets/_Project/Code/Shared/World/WorldConstants.cs) contains 32,768 voxels. I use two representations in [ChunkStore](Assets/_Project/Code/Shared/World/Chunks/ChunkStore.cs), a native-memory cache shared by the systems that query the world.

| Chunk contents | Storage |
| --- | --- |
| One block type, such as empty sky | One block type keyed by chunk coordinate. It consumes no packed voxel slot. |
| Mixed block types | A local palette of up to 16 types and two 4-bit indices per byte. The indices take 16 KiB per chunk, plus the palette and metadata. |

[Generation](Assets/_Project/Code/Shared/World/Streaming/ChunkGenerationPipeline.cs) and [meshing](Assets/_Project/Code/Shared/World/Streaming/ChunkMeshingPipeline.cs) have separate queues. Mesh uploads have a per-frame budget so a batch of completed jobs can be spread across frames. [Movement](Assets/_Project/Code/Shared/Gameplay/Features/Movement/MovementStep.cs) checks an axis-aligned box directly against voxels in short substeps. Collision and rollback can use a loaded chunk before its render mesh is ready.

### Navigation and procedural animation

A gap wide enough for a goblin can block a troll. The server's [voxel path search](Assets/_Project/Code/Shared/Navigation/PathSearchJob.cs) checks routes against body dimensions and movement capabilities. Reaching a player and getting a turn to attack are separate decisions. The [pack system](Assets/_Project/Code/Shared/Gameplay/Features/Pack/Systems/AssignPackAttackPermissionsSystem.cs) sorts members by server ID and allocates attack permissions within a shared budget.

On the client, [foot placement](Assets/_Project/Code/Client/Presentation/Characters/Locomotion/FootPlacement.cs) keeps a planted foot at its support point while the body moves. A shared [pose composer](Assets/_Project/Code/Client/Presentation/Characters/Poses/PoseComposer.cs) combines locomotion, aim and action layers for humanoids and creatures. A character can stand with its feet on different blocks while drawing a bow. Those bone transforms belong to the view, so changing a pose does not change how the server judges a hit.
