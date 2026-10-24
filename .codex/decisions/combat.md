<a id="бой"></a>

# Combat

Registry lifetime correction (2026-10-24, full static migration): the module registrations described below are now constructor-composed session instances. Earlier acceptance records describe behavior and packet/hash compatibility, not global access. Full migration verification and acceptance remain pending.

<a id="авторитет-и-время-попадания"></a>

## Authority and hit time

The client sends intent: tick, direction, and aim target. The server checks hits with Shared analytical shapes; presentation bones are not involved. A client “I hit” claim can be forged and removes the server's own rules.

History stores poses, Alive, and defense. The tick is bounded by the window (~15 ticks / 500 ms at 30 Hz) and RTT. A late projectile spawns at the claimed tick and catches up against historical hitboxes; fast flight uses substeps.

Since 2026-09-27, a strike is judged **at the active step's tick**, not windup start (ActionStepTiming.JudgedTickOf). Target pose comes from history; attacker pose is the command result. Request ID prevents replaying the same instance. Each active step checks the rollback window, or windup would consume its budget. Cosmetics use the same tick/defense predicate.

<a id="общий-шаг-и-модель-контента"></a>

## Shared step and content model

<a id="чтение-боевой-позы"></a>

### Reading a combat pose

User choice on 2026-10-13 (R11): shared `CombatPoseReader`, `CombatPoseTime`, and pure `CombatPoseGeometry` transforms. Strikes, projectiles, and volume/aimed abilities use one strict time rule. A tick equal to the server tick reads the current body. Another tick requires history, a valid window, and a target record. Missing history/records and future/too-old ticks must not fall back to the present. This removes false confirmations from the target's current location but may increase unconfirmed hits under latency. Zones and owner cosmetics explicitly check the present.

Shared code does not store zones: each consumer supplies its own buffer. The server reads feet from ECS; katana cosmetics read them from the view, with shape/heading from the mirror. Defense/side rules follow effect meaning: historical alive/defense filter strikes/projectiles, while ability selection does not itself forbid helping a protected ally. Including the source itself does not require history of other targets. The mechanic still accepts actions and decides projectile emission; the shared reader guards body-read time. A zero historical rotation becomes identity only in the arrow anchor.

PlayerSimulationStep is the pure owner step for actions, movement, rotation, stamina, and effects. The bridge transfers value-state. Separate movement would overwrite a dash; a lost reconcile phase would change replay. Do not remove replay-relevant fields to shrink packets.

Model from plan 12, completed on 2026-10-01:
- CombatActionDefinition: phases, input rules, instructions;
- instruction: trigger, targeting, atomic effects; Landed/HitTarget events fire at most once per launch;
- AbilityDefinition adds cooldown/charges;
- StatusDefinition holds effects; **everything lasting is a status**, including spawn, dash, smoke, invisibility, mark, and parry;
- ZoneDefinition defines enter/stay; “while inside” is a status refreshed by staying.

SerializeReference data has no Execute. CombatEffectEmitter emits requests; each mechanic executes them through one processor. A new combination does not need an ability class. Managed-type renames need MovedFrom; real assets need a validator/test. The order of sources/statuses/stats/processors/health controls processing time. Add each new request to cleanup in the same change.

Configs use asset references; components/network use IDs. A definition outside CombatCatalog is absent from gameplay/hash. Value buffers are bounded by CombatRuntimeLimits. Overflow rejects the item with an error; the validator checks reachable capacity.

<a id="статы-и-импульс"></a>

## Stats and impulse

MoveSpeed caches the speed stat; the resolver/snapshot writes it. Old Speed was removed: two independent values would diverge under a modifier.

CombatDamage.FullAmount multiplies source DamageDealt and target DamageTaken; a missing stat is one. Lifesteal uses a source window: the batch is destroyed before arrows hit. Cost: any source damage in the window heals.

PendingImpulse applies vertical speed once. Horizontal impulse stays in air and decays on ground by KnockbackKeptPerTick. Input overwrites horizontal velocity, so a one-tick push is short; repeated vertical impulse would become an engine. Jump-push distance is quadratic in speed; review values visually.

Ability swap (user, 2026-09-30): zero charges; preserve a running slot cooldown, otherwise start from the swap tick. Swapping in combat is forbidden. This prevents cooldown resets without a timer per ability.

<a id="владелец-здоровья"></a>

## Health owner

Decision on 2026-10-09 (R06): `HealthFeature` owns health as ordered stages, not one system. A single `ResolveHealthSystem` would satisfy the rule literally, but collect filters, damage, lifesteal, healing, and death in one class before the M8 boss. `EffectBatchId` orders dependent strikes. All sources, including drowning, already receive it in emission order, preserving the old order while removing dependence on Entitas entity creation order.

<a id="команды-pvp-и-статусы-защиты"></a>

## Teams, PvP, and defense statuses

Allies share TeamId. PlayerTeamPicker assigns the lowest free team and reuses released teams. Deriving it from growing NetworkId would collide after 256 connections. Creature team 255 is never assigned to players.

Players on different teams affect each other with mutual PvP. Since 2026-09-28, this covers **all** hostile effects. Helping an ally always works. CREATURES mobs are hostile to all players regardless of PvP and allied with each other.

CombatInvulnerability derives expiry from statuses and blocks all hostile effects. CombatInvisibility provides the shared hidden-target predicate; mob vision (`SenseMobTargetsSystem`) cannot see it. Manual player attacks are allowed.

Applied **direct** damage reveals both sides and removes the attacker's smoke defense that breaks on attack (2026-09-27). Spawn/dash defense remains. Indirect trap/burning damage neither reveals nor breaks defense: this is an effect flag, not inferred from source type. Damage is direct by default.

<a id="прицел"></a>

## Aim

Decisions on 2026-09-25, refined on 2026-09-27:
- CameraPosition is the actual camera; a final shoulder pose calculation would not match transitions. CombatAimOrigin clamps it within 16 m of the eyes; missing camera means eyes. Cost: 12 bytes.
- Client CrosshairProbe finds the first block/box of a **rendered** target. The command sends AimPoint/AimTargetNetworkId.
- The server accepts a point ahead on the command ray, clamps range, otherwise aims at blocks. Searching current server characters gave a different arc. Cost: another 16 bytes.
- Flight starts at the shooter, not the camera, toward the crosshair point; range is from the character. Server flight judges the hit: a false point behind a wall cannot send an arrow through it. Launch details are below under “Projectile launch”.

Camera collision uses the shortest of five DDA rays. CollisionProbeRadius is server data; one line does not protect the near plane from a slope. Cost: four extra rays and a closer camera in tight spaces.

A mark without target/range does not start, spend a charge, enter combat, or wait in the buffer. The server checks alive/side, historical range with 1 m tolerance, and camera visibility to two body points. The target may die/hide during windup; the charge remains spent.

Volume abilities see from the eyes and take targets from history at the claimed tick; the actor is not rewound. Zones use current targets and a ground origin: there is no past intent, and the zone center could intersect a ceiling. Capacity drops farther targets; NetworkId breaks equal-distance ties.

<a id="вылет-снаряда"></a>

## Projectile launch

User choice on 2026-10-07 replaces “from chest toward a point with shallow ballistic correction”: **projectile physics is shared by all; aim intelligence belongs to the shooter.** Player, creature, prediction, and pose use one rule. The projectile starts on the weapon side (chest + `ProjectileDefinition.LaunchOffset` in aim axes, scaled by shape height), flies straight toward the aim point, then follows normal gravity. No launch uses range correction: the player aims higher manually. Creature aim (`ProjectileArcAim`, `ProjectileLeadAim`) computes arc/lead and writes the single replicated `MobAimPoint`, used by pose and server. There is no separate creature launch formula. If the weapon side is behind a block, launch from the chest: no shooting around corners.

Bow-side offset belongs to the arrow, not the bow: a goblin fires the same Arrow without a weapon definition. Arrows fly like a normal BotW bow (user, 2026-10-08): 20 m straight, then −9.8 m/s². With gravity from the first tick, a straight launch was below the crosshair at 2 m; farther on, it passed under the target, crossed the camera ray from the bow side, and went left. Cost: beyond 20 m the player must aim higher. To avoid a floating look, arrows are fast (60 m/s, bow 40–60); parry-reflected arrows fall immediately. Knife and trap dart use the same straight path without correction (user, 2026-10-08). Their values instead keep drop at normal 10–15 m within ~0.5 m: knife 30 m/s and −4; dart 20 m/s and −4. Parry reflection also launches straight from contact toward the defender's validated point at incoming speed × `ParrySpeedShare`.

Judge hits along each substep segment; contact is the zone entry point. Anchor the arrow to the judged pose (same decision, 2026-10-07). A sphere checked only at substep endpoints missed a bat torso; a current-pose anchor during catch-up placed arrows a meter from a wolf.

<a id="снаряды-и-зоны"></a>

## Projectiles and zones

Since 2026-09-05, traps are thrown as TrapDart. On a block, effects emit without a target: damage/statuses are skipped, SpawnZone runs. No second wall-effect list. Expiring in air creates no zone.

Trap HitsCharacters=false skips characters and lets the trap fall to ground. This fixes the former chest-high zone; an extra “lower to ground” ray was rejected.

Smoke is an empty Smoke zone for 60 ticks, exactly the defense window. It stays after the player leaves. Cost: an entity only for visuals and an allowed empty zone effect list.

A zone has no NetworkObject/state stream: it is stationary and not a combat target. ZoneVisualMessage through the owner's bridge reports spawn/removal; creationIndex links them only inside this layer. Expiry guards against lost removal. SendLastingCombatVisualsToNewPlayersSystem resends through the new player's own bridge with remaining lifetime.

Knife/dart use the same ProjectileLaunch/AbilityAimPointFinder for prediction. The server spawns at the claimed tick and catches up through history. Key: ActionInstanceId+projectile ordinal; effect order is stable. A projectile whose point is known only to the server is not predicted. Live flight and catch-up use one `ProjectileFlight`. A separate catch-up step had diverged: it silently died in blocks, ignored `HitsCharacters`, and checked invulnerability itself.

<a id="парирование"></a>

## Parry

The window is a status, catches one strike, and closes with the stance. Its filter runs before invulnerability. ParryCaughtAtTick lets host cosmetics recognize a window already closed by the server.

Reply is an EffectSetDefinition (user, 2026-09-29), currently ParryStagger for 30 ticks. Its ID does not depend on the window source. A nested list needed an ability-effect address and did not work for a status. ParryReplyRequest emits next tick because current-tick processors already ran.

A parried strike finishes its arc and fades. The attacker is pushed back without a red damage flash. The owner shows sparks immediately; confirmation is suppressed by tick. The 30-tick window/26-tick recovery tuning is history of one-shot defense; current values come from defaults/assets.

<a id="форма-попадания-по-телу-и-позе"></a>

## Hit shape by body and pose

“Held in place” is action data (`RootedPhases`), user choice on 2026-10-17: troll club stuck in ground; in step 2, belly flop and dizziness after tornado. Rejected: “all creature attacks root” (goblin retreats while drawing) and a species flag (swing/tornado move toward the target).

Weak spot and phase shape, M8 (2026-10-16/17): head multiplier is a `BodyHitbox` field, not another component. The shape is replicated and recorded in history, so the multiplier works equally for strikes, projectiles, and katana prediction. Store an offset from 1 so an empty shape means a normal head. A lowered head after a strike uses discrete phase boxes in action data (`ActionPhaseHitbox`), set by the same shape owner that tilts a swimmer. No new history/mirror contract.

Troll club is `CreatureWeaponDefinition`, user choice on 2026-10-17 instead of planned `MeleeWeaponDefinition`. The model catalog needs a weapon ID, while a melee weapon requires a strike combo. Species attack tables define creature strikes; a combo for the same strike would duplicate it and describe a nonexistent combo.

2026-10-05, КП3 feedback: hits used the movement capsule, narrow enough for a one-block opening. Werewolf muzzle/rear protruded; a swimming/gliding player lay over a standing capsule. The user chose body/pose shapes over a wider vertical capsule (which would also hit empty side space) and “creatures only for now”. On 2026-10-07, torso/head boxes replaced the body capsule (“boxes on body parts, body and head only”). A bat capsule caught strikes and held arrows in empty space near wings. Wings, legs, and tail are not hit zones. Boxes rotate only with heading because the server does not know part poses. History stores each tick's shape, so lag compensation sees the target's actual past pose.

<a id="модули-атомарных-эффектов-и-процентное-лечение"></a>

### Atomic effect modules and percentage healing

User choice on 2026-10-14 (R24): explicit `CombatEffectModules`, one module per concrete `CombatEffectData`. A module validates catalog data/references, writes client/server comparison fields, and creates a mechanic request. Data stays passive. Existing ECS systems own runtime-request validation and health/status/movement changes. The registry contains only immutable type support, no combat state or runtime assembly scanning. Old switches/fallbacks for these operations are removed. The goal is colocated support for a new effect, not a confirmed bug fix.

Keep old tags and hash byte order; the module list itself is not hashed. Emitter keeps “effect → targets” order, one zone/projectile emission per batch, and separate damage filters. `ChargedShot` is registered for catalog/hash but emitted only by `LaunchChargedShotsSystem`. New targeting methods and lasting effects need their own handlers; this task does not move them.

`PercentHealCombatEffectData.MaxHealthShare` is a separate atomic effect: a finite nonnegative share of maximum HP. One `HealRequest` holds Amount and Kind (Absolute / MaxHealthShare). Multiply the share by Potency. `ApplyHealSystem` reads Max at application and clamps to it. No separate healing system. Dead targets and invalid numbers do not heal. Shares above one are allowed and capped by Max. The request is server-only, neither replicated nor predicted. Existing abilities/balance stay unchanged; SecondWind stays 35 HP.

<a id="источник-боевого-баланса-и-постоянные-id"></a>

### Combat balance source and permanent IDs

User choice on 2026-10-15 (R24), replacing the 2026-10-14 code balance source: existing SOs are the only source of live combat balance. Create new definitions with the normal Create Asset menu and add them to CombatCatalog manually. Drafts may stay outside it. This keeps Inspector tuning without copying values into C# and allows unfinished content to stay unpublished. Preserve existing asset GUIDs, IDs, values, and references. Keep `Link Combat Catalog`; remove `Rebuild Combat Content`, `Apply Baseline`, and the writer. Code recipes moved only to `Assets/_Project/Code/Tests/Combat/Defaults/` and do not create live content.

`CombatContentIds` in Shared holds named references to predefined IDs. Actions/{Abilities,Katana,Bow,Creatures} remains one ID space. `VoxTerra > Combat > Assign Free ID` assigns new IDs considering all definitions under `Assets/_Project`, including drafts. Editor-only `Assets/_Project/Editor/CombatIdRegistry.asset` reserves assigned numbers forever, including after asset deletion. For an already registered GUID, the command restores its original ID after Undo or manual damage without consuming a new number. Cost: an internal registry and validation. Reason: future saves must not point to a different definition under an old number. The registry is read-only in Inspector, outside Settings, Addressables, and runtime; it is not a second live-content catalog.

Shared `CombatCatalogValidator`/`CombatEffectsValidator` check exact references. `CombatCatalogKnownIds` stores definitions by ID; a reference must point to the same instance. Thus Editor-host also rejects an out-of-catalog copy with the same ID: catalog hash must not hide different referenced content. Editor adds persisted-asset and registry checks. `VoxTerra > Combat > Validate Combat Catalog` checks the selected catalog, otherwise `GameplayAssets.CombatCatalog`. `CombatCatalogBuildCheck` always uses the actual catalog from GameplayAssets, not a fixed path. Transition order and pending acceptance: [rework plan](../docs/plan-code-rework.md#r24-расширяемость-контента-и-источник-баланса). Targeting/lasting/trigger/input organization is outside the SO stage.

<a id="модули-выбора-целей"></a>

### Targeting modules

User choice on 2026-10-15 (R24), implementation approved: explicit `CombatTargetingModules` supports all 9 concrete `CombatTargetingData` types. A module combines settings/reference and instruction-context validation, old hash tag/payload, and target selection. The goal is one place to add targeting without coordinated switch edits. Cost: an explicit registry and infrastructure context. Modules are stateless, with no runtime assembly scanning. game, world, catalog, history, and prepared finders are passed through `CombatTargetingContext`, with no per-call allocation. Location: `Shared/Gameplay/Features/CombatAction/Targeting/`.

`StrikeVolumeTargetingModule` is registered for validation/hash but directs `FireActionInstructionsSystem` to the existing `StrikeVolumeJudge`. Generic targeting does not replace its historical hit query, hit records, or separate effect batches. Other modules keep their targeting and the strict shared `CombatPoseReader`, target order/NetworkId tie breaks, and allies/self/capacity filters. TrackedProjectile uses existing mob aim and `MobAimPoint`; it does not recalculate arcs through another path.

Modules also expose old aim range through `TryGetAimReach` and point-prediction support through `CanPredictAim`, replacing the three-range switch and separate AimedTarget ban. `StrikeVolumeFinder` gets shape through `module.TryGetStrikeVolume`. Preserve results; do not rewrite specialized `AimedTargetRules`, `ClearShotFinder`, or client `KatanaHitPredictor`.

Data classes still have no Execute. SerializeReference types, fields, and assets stay unchanged. Reject unknown types without fallback; a test checks registry completeness. Keep hash tags, payload field order, and bytes; the registry contents are not hashed. Lasting/trigger/input are outside this stage. Scope, results, and acceptance: [R24](../docs/plan-code-rework.md#r24-расширяемость-контента-и-источник-баланса).

<a id="модули-длящихся-эффектов"></a>

### Lasting effect modules

User choice on 2026-10-15 (R24), implementation approved (“go”): only validation/hash for five concrete `LastingEffectData` types move into stateless modules in `Shared/Combat/LastingEffects/`. Explicit `LastingEffectModules` contains `ModifyStatLastingEffectModule`, `InvulnerabilityLastingEffectModule`, `InvisibilityLastingEffectModule`, `ParryWindowLastingEffectModule`, and `LifestealLastingEffectModule`; shared bases are `LastingEffectModule` and `LastingEffectModule<T>`. The goal is one place for a type's checks/hash fields. Cost: separate classes and explicit registration. This is not an execution registry: runtime consumers and Stats/Health/Status mechanics stay unchanged, with no Execute in data or runtime assembly scanning.

Keep tags 1–5: ModifyStat writes Stat/Add/Multiply/StackPolicy; Invulnerability writes IsBrokenByAttacking; Invisibility has no fields; ParryWindow writes Reply; Lifesteal writes Fraction. The shared hash path keeps list count/order and tag 0 for null/unknown. `LastingEffectsValidator` still rejects null/unknown and more than one ParryWindow. A module checks only its type's previous conditions. Move validation unchanged, without stronger NaN/Infinity checks: changing allowed numbers needs a separate decision. Empty Reply remains valid; nonempty references must match the exact catalog instance.

SerializeReference types/fields, assets, balance, capacity calculation, and network stay unchanged. Trigger/input are outside this stage. Agreed order, results, and acceptance: [R24](../docs/plan-code-rework.md#r24-расширяемость-контента-и-источник-баланса).

<a id="модули-триггеров"></a>

### Trigger modules

User choice on 2026-10-15 (R24), full option 1: stateless modules in `Shared/Combat/Triggers/` combine basic validation, old hash tag/payload, and trigger calculations. Explicit `ActionTriggerModules` contains `PhaseDelayTriggerModule`, `WholePhaseTriggerModule`, and `EventTriggerModule`; shared bases are `ActionTriggerModule` and `ActionTriggerModule<T>`. The goal is one place for new-type support, including time/metadata. Cost: three modules and an explicit registry, with no runtime assembly scanning.

A module provides `TryGetPhaseOf`, `FiringCountOf`, `FirstFiringOffsetOf`, `FiresInPhaseStartedAt`, `IsRepeating`, and `TryGetEventOf`. `ActionTriggerClock` keeps both overloads and phase start through `CombatActionTimeline`. A module receives ready phaseStart and answers identically for server, owner, and visual. Typed `ActionTriggerClock.IsInsideItsPhase` delegates to the pure `PhaseDelayTriggerModule` formula; there is no second formula. Event triggers do not start firing by phase clocks. Keep tags 1/2/3 and hash field order: PhaseDelay — Phase/DelayTicks, WholePhase — Phase, Event — Event. Keep null/unknown handling.

`ValidateTriggerAfterRelease` and event/projectile cross-constraints remain shared and read module/Clock metadata. `ActionEventRecorder`, `ActionEventRules`, hit records, future/lag compensation, network, and ECS order stay unchanged. Data has no Execute; SerializeReference types/fields, assets, balance, and hash are preserved. Input is outside this stage. Agreed order, results, and acceptance: [R24](../docs/plan-code-rework.md#r24-расширяемость-контента-и-источник-баланса).

<a id="модули-правил-ввода"></a>

### Input rule modules

User choice on 2026-10-15 (R24), option 1: five stateless modules in `Shared/Combat/InputRules/` combine data validation, old hash payload, and input responses. Shared metadata: `ActionInputRuleModule`; typed bases: `ActionPressRuleModule<T>`, `ActionHoldRuleModule<T>`, `ActionReleaseRuleModule<T>`. `ActionInputRuleModules` has three explicit sets for the existing StartActionPress, ChargeHold, ContinueComboHold, GoToPhaseRelease, and CancelBelowChargeRelease. Keep their shared hash tags 1–5. The goal is one support owner per type while preserving three distinct Data bases. Cost: modules and explicit registration without runtime scanning.

`ActionInputRules`, `ActionInputRulesValidator`, and hash use one registry. Modules do not change ECS; data gets no Execute. `ChargeOf` still returns `ChargeHoldRuleData`; `ActionCharge` formulas, `CombatActionStateMachine` transitions, and consumer APIs stay unchanged. Check Cancel before phase transition regardless of release-rule order. Keep first Charge/GoToPhase, null/unknown handling, and error order. SerializeReference types/fields, live assets, balance, network, and ECS order remain unchanged. Order, results, and acceptance: [R24](../docs/plan-code-rework.md#r24-расширяемость-контента-и-источник-баланса).

<a id="контракт-предсказания-снарядов"></a>

### Projectile prediction contract

User choice on 2026-10-15 (R24), option 1, implementation approved (“yes”): existing `CombatEffectModules` gain optional capabilities `TryGetProjectile` (data → `ProjectileDefinition`) and `TryPredictLaunch` (data + readonly `ProjectilePredictionContext` → `ProjectileLaunch`). The goal is to remove the repeated SpawnProjectile/ChargedShot list from `ActionProjectiles` and `PredictedProjectileBuilder`. Cost: two methods in the existing module, no second registry. Context lives in `Shared/Gameplay/Features/Projectile/`; data stays passive, modules stateless.

The two answers are independent: a valid projectile consumes an ordinal even for AimedTarget without a predicted message; a null projectile consumes none. `ActionProjectiles.IsProjectileLaunch` uses `TryGetProjectile`; the builder uses the registered module. The builder still owns iteration order, ordinal, prediction keys, messages, and deduplication. Inject the registry through the constructor: `PlayerNetworkBridge` supplies Default; tests supply their own instance without changing global Default. `ChargedShots` formulas, helper, and server systems stay unchanged. SerializeReference types/fields, assets, balance, hash, and network remain unchanged. Normal-balance checks, matching test Server/Player builds, host + separate-client acceptance, and mandatory value restoration: [R24](../docs/plan-code-rework.md#r24-расширяемость-контента-и-источник-баланса).
