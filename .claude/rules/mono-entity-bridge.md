---
paths: ["**/Presentation/**", "**/*View.cs", "**/*Registrator.cs", "**/*Factory.cs", "**/*Bridge.cs", "Assets/_Project/Prefabs/**", "Assets/_Project/Code/Client/UI/DebugOverlay/**", "Assets/_Project/Code/Client/UI/CombatDebug/**"]
---

<a id="мост-unity--ecs"></a>

# Unity–ECS bridge

Pitfalls: `.claude/pitfalls/fishnet.md`. Network bridges: `net-layer.md`. Models and poses: `character-presentation.md` and `combat-presentation.md`.

<a id="граница"></a>

## Boundary

- `MonoBehaviour` displays state (`*View`), passes external data to ECS (`*Registrator` / `*Bridge`), or does frame-only work such as the camera.
- The plain `NetworkSimulationClock` service drives ticks from FishNet `TimeManager`. No game logic in `MonoBehaviour`.
- If a system needs to call a `GameObject` directly, stop and agree with the user.
- Components must not hold Unity object references. An external registry maps objects to entities; the network key is `NetworkId`.
- Views and cosmetics read entity components, not bridge or replicator fields. Shared combatant cosmetics use the same data for players and mobs.
- Player presentation reads the entity through `PlayerPresentationReader`; it is the only place that chooses owner input over replicated data (look, action start tick). `CharacterView` finds its entity by `EntityReplicator.NetworkId`; local UI (camera, crosshair, vitals, debug overlay, chunk borders) uses `LocalPlayerEntity`, the `LocalPlayer` flag. Like `MobView`, the view takes only the root transform and `NeedsOwnSmoothing` from the bridge. Before both `CapsuleShape` and a full `Appearance` arrive, the view builds no parts or weapons and is not posed.
- Presentation may use `Time.deltaTime`; it is not part of replay.

<a id="позиция-и-форма"></a>

## Position and shape

- Character `Position` is at the feet. The prefab root and rig feet share this point; network components are on the root.
- Shape radius and height come from components. Derive model scale from shape, never the reverse. Hats and other body parts do not change collisions.
- Model height and physical shape may differ. Sizes and checks: `movement.md` and `character-presentation.md`.

<a id="отладочное-отображение"></a>

## Debug display

- The user prefers Minecraft-style debug tools: compact panels at screen edges, clear shortcuts, and separate geometry toggles (chunk borders: F3+G). Record all shortcuts and data-source limits in `Documentation/debugging.html`.
- Panels read ECS/prediction and do not change simulation. Mark server data as unavailable on a separate client when it is not replicated. Keep the normal game HUD's place and purpose.
- CombatantGizmos is shared by players and mobs. BodyHitboxFinder/AddZonesTo provide real zones with ECS heading. By default show torso (orange), head (red), and the current voxel collision box (yellow). Enable the flat-ended separation cylinder (cyan) separately. Box and cylinder always use simulation Position. Follow displayed model moves only combat zones to VisibleBody.position, preserving ECS size and heading. Show the source label on the selected character. Bones and model mesh do not define shape; do not invent a shape without an entity.
- F3+B in Editor/Development Build cycles hitboxes → collision → both → off. Every enabled mode shows all combatants' strike volumes: the action target-search volume (`StrikeVolumeFinder.FindFirstTargetVolume`, `ToWorld` from visible feet using `LockedYaw`), white outline throughout the action, red in the active phase. Separation appears only in “both”. CombatantShapeDisplay draws every CombatantView's shapes over the game without Gizmos, at the ready VisibleBody of the current frame. Position and heading are already smoothed, sizes come from ECS, and the voxel box follows world axes. No separate smoother; use the ECS pose until the body is assembled. Scene View and Game share CombatantShapeLines. CombatantGizmos settings affect only Scene View and keep the exact tick pose. The game mesh is hidden through Scene Visibility. F3 shortcuts do not toggle the world panel on release. The regular Area material keeps depth testing; its debug copy disables it.

- Show remaining ticks on the matching axis; only owner tick and claimed attack tick are explicit references. Unreplicated server counters stay unavailable on clients. Count projectile simulation entities, not visual arrows. Format diagnostic numbers with invariant culture. `DebugOverlayView` height comes from `CombatDebugText` declared line counts; extra lines cut the last line, which is the rejection reason.

<a id="сглаживание"></a>

## Smoothing

- Frames interpolate the 30 Hz simulation. Copying position once per tick is not enough.
- `NetworkTransform` smooths remote objects on a client; `NetworkObject` prediction smooths the owner on `Rig`.
- Narrow exception: on the host, `RigSmoothing` smooths remote players and mobs. `HumanoidPose.SmoothRig` uses `PlayerNetworkBridge.NeedsOwnSmoothing`; `MobView` uses `MobNetworkBridge.NeedsOwnSmoothing`. Server `NetworkTransform` does not interpolate. Move the graphical object (`Rig`, body root), not the network root. Do not extend this to other cases.
- Never put two smoothers on one transform. Do not add a custom `NetworkTickSmoother` to the prediction graphical object.
- `Container.BindExecutionOrder` sets frame order. The camera reads the current frame's smoothed pose. Body attachments (stuck arrows, stars, death cubes) are positioned in `LateTick` after bodies: rig 40, characters 50, creatures 65, death cubes 68, stuck arrows 69, visual instructions 70, hit markers 71, camera 100, stars 110. During `Tick`, the body still has the previous frame's pose.

<a id="фабрики-и-физика"></a>

## Factories and physics

- Systems and factories create entities. Factories must add every component required by matchers: a missing component silently excludes an entity from a group.
- Load normal content through `IAssetsLoader`: `Async` suffix, `CancellationToken` last. Hold the returned `AssetLease` or `AssetGroupLease` while in use, then `Dispose` it. A raw asset reference does not replace ownership.
- Normal prefab factories and pools use the loader. A ready prefab from a retained catalog may be instantiated through `GameObjectFactory.Create`. Destroy instances and pools before releasing the lease. Procedural GameObject/Mesh objects (such as ChunkViewPool) are not loadable content.
- Network prefabs come from FishNet's `Assets/DefaultPrefabObjects.asset` collection, without Addressables. Details: `net-layer.md`.
- `Rigidbody`, `CharacterController`, and `Physics.Simulate` are forbidden in simulation. Unity colliders and raycasts are allowed outside rollback: interaction, trigger zones, selection, cosmetics, Editor.
- Do not create chunk mesh colliders on server or client. World queries use voxels (`voxel-world.md`).
