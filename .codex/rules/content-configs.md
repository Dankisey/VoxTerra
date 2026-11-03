---
paths:
  - "Assets/_Project/Settings/**"
  - "Assets/AddressableAssetsData/**"
  - "**/Infrastructure/ConfigLoader.cs"
  - "**/EntryPoint/Content/GameplayAssets.cs"
  - "Assets/_Project/Code/Shared/Combat/**"
  - "Assets/_Project/Code/Shared/Gameplay/Features/CombatAction/Targeting/**"
  - "**/*Settings.cs"
  - "**/*Definition.cs"
  - "**/*Catalog*.cs"
  - "Assets/_Project/Code/Editor/Combat/**"
  - "Assets/_Project/Editor/CombatIdRegistry.asset"
  - "Assets/_Project/Code/Tests/Combat/Defaults/**"
  - "Assets/_Project/Code/Editor/Characters/**"
  - "Assets/_Project/Code/Editor/Mobs/GoblinGameplayContentBuilder.cs"
  - "Assets/_Project/Code/Shared/Infrastructure/**"
  - "Assets/_Project/Code/Editor/Vox/**"
  - "Assets/_Project/Code/Tests/Vox/**"
---

<a id="конфиги-и-каталоги"></a>

# Configs and catalogs

These rules apply to new configs and edits to existing ones.

<a id="загрузка-и-срок-жизни"></a>

## Loading and lifetime

- Register ScriptableObjects from Settings/ in Addressables with the `configs` label. `GameplayAssets` is the scene reference root; `ConfigLoader` loads it through IAssetsLoader and holds its lease. GameplayInstaller reads only the ready root.
- `AddressablesContentMenu.Configure` packs referenced configs together to avoid cross-bundle duplication.
- Settings-link commands write references to `GameplayAssets`, not scene installer fields. Before creating content, validate the root, Addressables setup, and external dependencies. Validate all fields and types before assigning a reference set. Linking does not reset authored values or save open scenes. Register configs separately from full project setup.
- Update catalogs before the first asset or scene load. Once loading starts, `AddressablesUpdateService` blocks catalog updates and cache clearing. Do not replace current-session configs.
- Balance, movement, and ID catalogs must match between server and prediction. A CDN does not replace combat hash validation or authoritative terrain parameters. New content takes effect on the next app launch.
- The local profile runs without cloud services. Use Remote.BuildPath/Remote.LoadPath only with an explicit CDN URL. Test delivery of a new catalog and bundles separately in a build.

- One address shares one load operation with independent owner leases. Cancelling one waiter must not cancel another owner's operation; finish native Addressables work before cancellation cleanup. UnloadSceneAsync releases its input load handle: release only the unload handle afterward. Keep prefab dependencies until deferred Destroy finishes.

<a id="ссылки-и-идентификаторы"></a>

## References and IDs

- Configs reference definition assets. Simulation and network messages store numeric IDs, without Unity object references.
- A combat object with an ID is a ScriptableObject derived from CombatDefinition. CombatDefinition.IdOf converts a reference to an ID; null returns 0.
- IDs are unique within their kind. AbilityDefinition and other CombatActionDefinition types share the Actions space. Require source kind where action, projectile, status, and effect-set ID spaces overlap (CombatSourceKind).
- Add production combat assets manually to the matching CombatCatalog list. A draft outside the catalog is excluded from ID lookup and hash. Shared `CombatCatalogValidator`/`CombatEffectsValidator` check exact reference instances against definitions in `CombatCatalogKnownIds`, not just ID presence, including Editor-host startup. Reject an out-of-catalog copy with the same ID: a matching hash does not verify another instance's content. An invalid catalog must block server startup. `CombatContentHashWriter` writes little-endian bytes by hand (not `BitConverter`) and hashes definition references by ID. `SortedById` skips only `ReferenceEquals` null, so destroyed assets still enter the hash. Hashed enums (`ActionEvent`, `StatusStackPolicy`) have explicit values: append only, never renumber.
- Assign new definition IDs with `VoxTerra > Combat > Assign Free ID`. It checks all definitions under `Assets/_Project`, including drafts, and all previously issued IDs. For a GUID with a reservation, restore the original ID after Undo or manual damage instead of issuing a new one. Permanent registry `Assets/_Project/Editor/CombatIdRegistry.asset` keeps reservations after asset deletion; issued IDs are never reused. This is Editor-only data, outside Settings/Addressables and runtime content, with a read-only Inspector. Do not delete the registry to free IDs.
- `VoxTerra > Combat > Validate Combat Catalog` checks the selected CombatCatalog, otherwise the actual `GameplayAssets.CombatCatalog`. Before a build, `CombatCatalogBuildCheck` always checks the GameplayAssets catalog, never a fixed-path substitute, and fails with `BuildFailedException`: Unity only records other exceptions in the report and may complete a build with a broken catalog. Editor checks add asset persistence and the ID registry to shared runtime validation. Validation does not rebuild definitions or fix balance.
- Poses are client ActionAnimation assets without combat IDs. ActionPresentationCatalog references actions and poses; combat definitions do not reference poses. Cosmetics are excluded from the combat content hash.

<a id="структура-и-значения"></a>

## Structure and values

- `MobSettingsValidator.TryValidate` coordinates validation in diagnostic order. `MobPopulationValidator`, `MobAttackSettingsValidator`, and `MobNavigationSettingsValidator` own population, attack/behavior, and flight/path checks; faction/body/hitbox checks stay with the entry validator.

- Kinds with different data use separate classes. MeleeWeaponDefinition, BowWeaponDefinition, and CreatureWeaponDefinition inherit WeaponDefinition and hold no fields for other weapon kinds. CreatureWeaponDefinition is only a creature's held model with a model-catalog ID, no strikes. The species attack table chooses attacks (decision 2026-10-17). Player melee weapons always use MeleeWeaponDefinition with a combo.
- Split large settings by role. CharacterAnimationSettings references four assets for legs, arms, torso, and combat poses.
- [Header], [Tooltip], [InspectorName]: simple English. XML comments: simple English. Use common words in names (Animation, not cue).
- Existing ScriptableObject assets are the only production combat balance source. Edit values and references in the Inspector. Create new definitions through the normal `VoxTerra/Combat` Create Asset menu. Production authoring does not move values into C# or recreate assets; preserve GUIDs, issued IDs, and references. `Link Combat Catalog` only links an existing catalog.
- `CombatContentIds` keeps named starter-content IDs in Shared: Stats/DamageTypes/Statuses/Weapons/Projectiles/Zones/EffectSets/Actions; Actions groups: Abilities/Katana/Bow/Creatures. `MobSpeciesIds` does the same for mob species. Both are contracts for known content, not balance data or a new-ID allocator.
- Code recipes `CombatCatalogDefaults`, `CombatStatDefaults`, `CombatStatusDefaults`, `CombatWeaponDefaults`, `CombatAbilityDefaults`, `CreatureCombatDefaults`, and `CombatDefinitionFactory` live only in `Assets/_Project/Code/Tests/Combat/Defaults/`. They create isolated test data; production tools and runtime never call them. `Rebuild Combat Content`/`Apply Baseline` and the production content writer were removed. There is no second production balance creation path.
- Catalog validation and hash writing for `CombatTargetingData` belong to the same `CombatTargetingModules` module that selects targets ([combat.md](combat.md)). Register each new type explicitly; reject unknown types. Moving support must preserve old hash tag/payload and SerializeReference types/fields. Do not rewrite existing SO content.
- `LastingEffectData` validation and hash fields belong to `LastingEffectModules` in `Shared/Combat/LastingEffects/`. The session container owns its instance and injects it into `LastingEffectsValidator` and `CombatContentHash`; catalog validation and the content handshake receive their collaborators through constructors. Editor/test entry points compose instances explicitly. The same session composition applies to all five module families: effects, targeting, triggers, input rules, and lasting effects. No global `Default` registry. Modules do not execute mechanics. Shared `LastingEffectsValidator` keeps null/unknown rejection and at most one parry window. Moving code preserves tags, field order, numeric validation, and SerializeReference assets ([combat.md](combat.md)).
- `GeneratedAssetLabel` stores `VoxTerraGenerated` in asset metadata and preserves unrelated labels. Generator cleanup must identify owned assets by this marker, not folder membership; the utility does not enforce deletions itself.
- Basic validation and existing hash fields for `ActionTriggerData` belong to `ActionTriggerModules` in `Shared/Combat/Triggers/`, alongside type metadata/calculations. Charge-release/projectile relationship checks stay shared. Preserve tags 1/2/3, SerializeReference types/fields, and assets ([combat.md](combat.md)).
- Validation and existing hash fields of the five Press/Hold/Release types belong to `ActionInputRuleModules` in `Shared/Combat/InputRules/`, alongside input answers. Keep the three Data bases, SerializeReference types/fields, shared hash tags 1–5, and error order. SO assets define production balance; do not move charge formulas/state changes into modules ([combat.md](combat.md)).
- Pose code must not overwrite authored weapon offsets in WeaponVisualCatalog. Tests check placement boundaries, not exact tuned numbers.
- PlayerSettings defines body shape and starting abilities; SpawnSettings finds spawn positions. The starter set has three references; empty slots are valid. Current choices: kick, knife throw, second wind. Planned start as abilities unlock: an empty set.
- Do not derive an ability set from catalog order. The server validates and assigns it; observers read the replicated set.
- Species weight uses `MobSpeciesDefinition`: `KnockbackShare` (push share), `IsStaggeredOnlyInWindows` and `WindowStaggerTicks` (interrupt only in action windows), optional `StaggerHitbox` stun boxes. Creature combat actions own `IsUnparryable`, `InterruptiblePhases`, `ChasePhases`/`ChaseSpeedShare` (with `ChasesAlongCourse`, `ChaseSlowdownPhases`, `WallStaggerTicks`), `HitFollowUp`, `SpinPhases`/`SpinDegreesPerSecond`/`SpinSlowdownPhases`, and `LeapDistance`/`LeapHeight` ([combat.md](combat.md)). Only server mob simulation reads these fields. Like `RootedPhases` and phase boxes, they are excluded from combat content hash.
- Species attacks use the `MobSpeciesDefinition.Attacks` table (`MobAttackOption` row: catalog action, distance, weight, cooldown, wait after any attack `TicksAfterAnyAttack` for an opener, reach check `IsReachChecked` with margins in `MobSettings`, windup lead `LeadShare`/`MaxLeadTicks`), up to 8 rows. Phase filters and exclusion from random selection are in `MobAttackOption`; later-phase cooldown share is `MobSpeciesDefinition.LaterPhaseCooldownShare`. No single attack field ([mob-behaviour.md](mob-behaviour.md)).
- `MobSpeciesDefinition.Faction` is a `MobFaction` enum, separate from player PvP teams. `MobSettings.Factions` defines within-faction relations (default `Neutral`); `FactionRelations` defines mutual relations between factions. Missing pairs are neutral. Existing `Creatures` is explicitly hostile to the shared `Players` faction.
- `MobSettings.Spawning` holds population settings separate from species: camp chance 1/16 per XZ column, wanderer 1/128; shared camp timer 27000 ticks (15 minutes), reset on every death, paused by a player inside the camp area plus one chunk XYZ. Wanderers cannot spawn within 24 m XZ or in any player's view (160° cone plus rays). The first whole group may exceed budget 2; otherwise group restoration cannot work. Validate values.
- `MobSpeciesDefinition.CanBeThrown` allows a band leader to grab and throw this creature (archer and spearman).
- Camp composition is a separate `MobCampDefinition` asset (`Settings/Mobs/Camps/`) in `MobSpawnSettings.Camps`: composition weight, queue slot budget, `MobCampGroup` rows (min–max places and `MobSpeciesChance` weights, each place rolls its own species), and optional leader chance for the first camp place. The world selects composition by weight in list order (reordering changes a world with the same seed), then rolls leader, row counts, and place species through `RandomStream.Spawn` from the location key. Current camps: wolves 6–8 (budget 3, weight 3), bats 6–8 (5, 3), goblins 5–7 (2, 3), band of 4–6 goblins and a 100% troll leader (3, 1). Goblin and band rows have equal archer/spearman weights; spearmen also wander. Wanderers use weighted `MobSpawnSettings.Wanderers`, without leaders. Every species in compositions, wanderers, and debug references (`MobSettings.DebugLargeSpecies`, `DebugCamp`) must be in `MobSettings.Species`; `MobSettingsValidator` checks this. Empty lists are valid. Species queue cost: `MobSpeciesDefinition.PackTurnCost` (troll 2). `MobCampContentBuilder` (from `Create Mob Content`) creates assets only if missing; it does not overwrite tuned data.

- Spawn population follows player-centered server simulation columns, not visual residency. `MobSpawnVisibility` checks center and side body samples; missing chunks anywhere in the conservative eye-to-sample chunk bounds cannot prove a hidden spawn.

Combat content behavior: [combat.md](combat.md). Pose/model authoring: [combat-presentation.md](combat-presentation.md). Rig sizes: [character-presentation.md](character-presentation.md).

- VOX RGBA entry i stores color index i + 1; index zero is absent. Parts imported with color groups use palette rows of 32 colors as `CharacterColorGroup` values; within a row, each block of 8 places is one `ColorRamp` step ([character-presentation.md](character-presentation.md)).
