<a id="персонаж-и-отображение"></a>

# Character and presentation

<a id="pixelart-ui"></a>

## PixelArt UI

Agreed on 2026-10-24: VoxTerra UI uses PixelArt at actual image-pixel resolution. One drawn pixel is one image pixel; do not default to artificial 3x3 blocks or another enlarged-pixel grid. Larger features or deliberate UI enlargement need a real design/readability purpose. This keeps fine pixel detail instead of forcing a coarse look. The [UI principles](../docs/ui-principles.md#pixelart-and-actual-pixels) define authoring and review; the [UI rule](../rules/ui.md) routes interface work. Clarified by the user on 2026-10-24: the rule is about drawing the source image; scaling on screen is expected.

<a id="ui-stack-и-масштаб"></a>

## UI stack and scale

User choices on 2026-10-24 for M9 ([plan](../docs/plan-m9.md#ui)):

- **UI Toolkit** for all menus, HUD, and windows; world-space panels (Unity 6.2+) for labels above characters. Reason: many list/grid windows ahead (inventory, abilities, editor, settings), shared USS states, and text diffs that agents can edit. uGUI has a Pixel Perfect toggle and stronger shaders; UI Toolkit needs integer `px` sizes and rounded positions in motion.
- **Fractional scale** (Scale With Screen Size behavior): the UI keeps the same screen share on every monitor; uneven pixels on non-multiple resolutions are accepted. Texture filtering is chosen by eye on the first screen.
- **Art pipeline:** the agent writes image-generator prompts from Cube World, Trove, and Terraria references; the user iterates and draws final assets in Aseprite at true pixel resolution. Generated images are concepts, not assets: generators fake pixels with uneven enlarged blocks.
- **Font:** an existing pixel font with Latin glyphs; missing Cyrillic glyphs are drawn for nicknames.
- **Fonts chosen on 2026-10-25:** [monogram-extended-ua](https://github.com/dmitriy-shmilo/monogram-extended-ua) (CC0, fork of datagoblin's monogram with Russian and Ukrainian) for all text, so no glyphs need drawing; [Minogram 6x10](https://frostyfreeze.itch.io/pixel-bitmap-fonts-png-xml) (CC0, Latin only) for titles. Minogram ships as PNG + XML, so an Editor importer builds a TextCore `FontAsset` from it (public `glyphTable`/`characterTable`, `atlasTextures`, `ReadFontAssetDefinition` checked in 6000.3.22f1). Converting it to TTF by hand in BitFontMaker2 was the alternative.
- **UI logic is MVVM on R3 (2026-10-25).** A ViewModel is plain C# without UI Toolkit: state as R3 reactive values, actions as methods; a View binds elements to it in code and disposes subscriptions with the screen. Reasons: ViewModels are testable without a panel, one ViewModel serves mouse and gamepad, and big data-fed windows (editor, inventory, abilities, settings) stay small. R3 is already approved for UI; bindings stay explicit and reflection-free. Rejected: keeping presenters (logic mixed with element code) and UI Toolkit runtime data binding (property bags fall back to reflection, per-frame polling, harder to debug). Values that change every tick, such as health, may still be read each frame by the View.
- **Menu layout (2026-10-25):** Minecraft main menu structure, Risk of Rain 2 pause menu and button states. Hosting is hidden behind Play; Invite friends in the Esc menu opens the session, as Minecraft's Open to LAN does. The player does not have to think about hosting to play solo.

<a id="расы"></a>

## Races

User choice on 2026-10-24: five races (human, orc, beastfolk, lizardfolk, frogfolk) change appearance only, on the shared rig. Different proportions would change capsule, `BodyHitbox`, hit history, eye height, and camera, and give smaller races a combat advantage. Colors are race palettes for skin, hair, and eyes, stored as indices. The torso is the base body; M10 armor covers slots at display time without changing appearance data. User clarification on 2026-10-29: the base torso is skin with underwear; clothing is supplied by armor. The male art study follows this first, with female and other race bodies still pending. The editor clothing-color choice will tint underwear, separately from skin. Both skin and underwear need a base tone plus a slightly darker accent tone; underwear accents follow its waistband and hems. User clarification: a darker tone means the neighboring darker entry of the selected palette ramp, not a multiplied RGB color or a color from an unrelated ramp. Skin and underwear selections must resolve both palette entries together.

User choice on 2026-11-09: every race owns its clothing palette in `CharacterRace`, like skin, hair, and eyes; the orc wears hide shades, so one catalog palette for all races no longer fits.

User choice on 2026-11-09: every race gets racial bonuses later; they do not change body shape, capsule, `BodyHitbox`, or camera. The beastfolk transformation into a bigger form is an ability path, not a racial bonus, and needs its own design ([concept](../docs/concept.md#класс-оружие-и-активные-способности)).

User choice on 2026-11-01: each palette choice is a `ColorRamp` of up to four authored Duel256 tones, and voxels pick a ramp step. Study tones are not always neighbors in one Duel ramp (skin and brow shades shift hue), so ramps list tones explicitly instead of an index plus neighbors. Option 0 of every human palette is the accepted study look. Ramp colors reach the shader raw, like vertex and block colors, so the game matches the accepted Unity renders and the world; the cost is that Unity shows colors lighter than MagicaVoxel (linear project). Rejected: one gray-times-color tint (muddy shades against the ramp rule) and true sRGB ramps (darker than the accepted renders and the world). Old race parts stay at step 0 on the same path. Eyes are drawn on human heads (one face per gender for now), brows are permanent parts colored by a darker hair step, lids and soles are baked, the ponytail tie follows clothing, and blush is removed until it is redrawn. Human hands and feet use their own part IDs. Human parts reach the catalog through `character_study_import.py` and the manifest-driven `RaceContentBuilder`; other races move to it with their upgrade.

<a id="отладочные-формы-бойцов"></a>

## Fighter debug shapes

Agreed on 2026-10-13: F3+B cycles hitboxes, collision, both, off. Separation appears only in the combined mode. Shapes are available in-game for all players/mobs in Editor/Development Build. A shared line builder reads ECS components for Scene View and the game mesh; the two views do not maintain separate shape copies. After movement checks, the user chose all game shapes at the smoothed model: position/heading come from ready VisibleBody, dimensions from ECS; the voxel box keeps world axes. No second smoother. Exact tick position/heading remain in Scene Gizmos; Scene Visibility hides the game mesh there to avoid overlapping pose sources. A material copy draws edges over the world so the model does not hide the internal shape. Normal materials/simulation stay unchanged.

**Cost:** rebuild one reusable mesh per frame only while the mode is on. **Check:** full F3+B cycle with Game Gizmos off, both key orders, F3 visibility preserved, player/mob colors, cylinder with flat ends, cleanup on exit. **Revisit for:** selecting individual bodies or filtering distant shapes.

<a id="арматура-и-размеры"></a>

## Armature and dimensions

M6 accepted on 2026-09-29: one CreatureRigDefinition/Binder/View path for player/creatures. No Avatar, Animator, controller, or clips; animationType=None. Humanoid does not handle quadrupeds; retargeting is not needed after the user banned clips on 2026-09-03.

The definition has bone slots and limbs with chain/type/side/phase. A flat list does not describe a leg. Prefab tags/naming conventions are harder to validate and do not store anatomical values.

build_character_rig.py builds the armature; MagicaVoxel builds organic parts. Export FBX_SCALE_ALL; the table uses Unity axes, +90° X cancels exporter's −90°. Bake Axis Conversion stays off. Values are reproducible and visible in diffs.

Keep the shared biped armature; parts/shape scale provide differences. **Revisit for:** different species proportions. **Replaced in M6:** Humanoid for ready clips, Blender clips from 2026-08-29, clipped upper body, Avatar for gestures.

Model 2.0 m / 32 art voxels; shape 0.8 × 1.9375 m / 31 voxels (2026-08-29). Old 1.6875 and shape=model height are canceled. Height 2.0 left no ceiling tolerance under ceil(y+height)-1.

Heights are multiples of 1/16 m. ScaleFor=shapeHeight/SHAPE_HEIGHT, normal scale 1. CharacterCatalogAssetTests links script HEIGHT, RIG_HEIGHT, SHAPE_HEIGHT, and PlayerSettings. Head is 12 voxels / 0.75 m; maximum part width 12.

Torso bottom is at Hips and extends to UpperChest. Only this part stretches to meet the head. Raising the pelvis requires shortening the torso .vox parts: on 2026-08-30, pelvis 0.375→0.5 m, torso 14→12 layers.

M8 troll (2026-10-17): its own armature with character bones, values at normal height 2.0, uniformly doubled by the prefab. Bones define proportions (plan: “do not fake them with scale”); uniform scale defines only size. Poses, guards, seats, and sway authored at normal height grow automatically. A 4 m armature at scale 1 would need copies of every setting/track in troll meters. Parts use half-sized art voxels, giving the same world grain as the player: 0.0625 m.

Belly has its own spine bone and composer layer, like wolf tail/jaw. Moving the part mesh outside the composer would create a second animation path ([creature pose](../rules/character-presentation.md)). The bone belongs to the spine, not pelvis, so torso lean carries the belly.

Grip at contact points (2026-11-02): track hand points of a held weapon and the bow nock mark where the weapon or string touches the hand, and the wrist is placed from the hand's grip point. The finger hand has a front and a palm, so a wrist-centered grip pushed handles through the palm and the arrow through the fist; moving the wrist instead of the weapon keeps every authored blade arc, the bow center, and `Arrow.LaunchOffset` unchanged. Goblins use the same bow hold so they can move to finger hands without new grip data.

Bendable fingers (2026-11-01): each phalanx is a rigid piece on its own bone, not a skinned finger mesh, matching the floating rigid parts of the rest of the body. All pieces live in one hand part as a list, so a hand stays one catalog part and one attachment slot. Finger poses come from a small set of named hand shapes blended in one composer layer, not per-track finger keys: tracks keep their current size and one shape list serves every weapon. Joints sit at the center of the finger section: on the sketches a back-edge joint sank the curled first phalanx into the palm, and a palm-edge joint opened visible gaps; the center joint shows small steps on bends but reads in every shape. Fingers sit half a voxel apart: flush fingers read as one plate from the back and palm side, and the pieces are separate meshes, so an off-grid finger offset costs nothing at runtime.

<a id="внешность"></a>

## Appearance

User choice on 2026-10-26: appearance is race, gender, and choice/palette indexes into a `CharacterRace` asset, not part ids and RGBA. A race cannot mix with another race's parts by construction, validation is a bounds check, and the packet is about ten bytes. Cost: reordering race lists changes saved looks, so M12 saves need stable ids. Gender owns head, torso, and the face and feature lists; hairstyles are shared. Faces moved to the gender on 2026-10-26 (user choice): female lashes belong to the eye part, so each eye shape needs a male and a female version, which the generator makes from one drawing; a lash part on the gender or on the head would fit only one eye shape. Colors use per-vertex color groups and four shader colors instead of separate meshes per group: eye whites, belt, and soles keep their drawn color, and one part may mix skin and hair. Server validates/writes the component; replicator transfers it to observers.

Wolf gender presentation (accepted by the user 2026-10-27): use the common accepted head shape with female lashes in each eye option and the accepted female torso silhouette. The user accepted the gender read on the stand. Manes and tail shapes are shared.

Wolf seated-tail motion (user choice, 2026-10-27): lift the tail backward/upward as the stagger seat blends in, then release it with standing. Preserve both accepted meshes and use the existing TailMotion/TailLayer path; the seat weight drives the extra lift directly to avoid a second lag behind the sinking hips. This is cosmetic and does not change simulation shapes. Final maximum: 85 degrees. The user accepted the bushy tail intersecting flat ground by about 1.4 cm; preserve this pose without raising the whole tail.

Wolf face selection (user choice 2026-10-27): six ready Face options combine three fur patterns with Calm/Stern eyes; Calm is the default. The user approved full-head replacement for these options when integrating the art: a Face part in Head replaces the main head, while human/orc eye Attachments keep their existing path. This changes no appearance fields, wire format, or editor rows and avoids overlapping colored head shells. Cost: twelve wolf face meshes across two genders. Catalog validation and the picker restrict the override to Face. The accepted muzzle is 0.9375 m deep; only the head-depth art limit grows to 1 m, width stays 0.75 m and gameplay shapes stay unchanged.

Presentation ownership agreed on 2026-10-13 (R20): appearance, equipment, and action input have distinct owners. Appearance changes preserve armature, pose clocks, and weapon/glider instances. A shared Destroy formerly also rebuilt appearance, mixing two lifetimes. Final view teardown releases all instances, including hidden weapon pieces and the wing while Rig still exists. Meshes/materials remain shared catalog resources. Cost: explicit composition of three objects. Network reading is not unified here; that is R08.

Part membership agreed on 2026-10-13 (R22): the user chose full implementation for one future visual-addressing scheme by role/body part, despite low current iteration cost. Assemblers emit Changed events; explicit registration replaces per-frame hierarchy search. Effects invalidate caches on events; Bone reflects attachment, including hand/sheath switches. Cost: every Renderer creator must register/unregister it. Tests cover late parts, bowstring, inactive glider children, death, and cleanup. No new effect styles here; the list supplies parts, not a universal VFX pipeline.

<a id="процедурная-поза"></a>

## Procedural pose

All motion is code. A planted foot keeps its world point; swing finds the surface through voxels. Floating hands/feet need no knee/elbow IK. **IK review and regressions:** [locomotion-debug-log.md](../docs/locomotion-debug-log.md).

FootPlacement stores points/swing/previous root beside the view. This is client state, not gameplay/network/replay; there is no reason to move it into Shared components.

ActionPresentationCatalog holds poses and trigger-based visual instructions, outside combat hash. Old CombatPresentation/CombatAnimationCatalog and animation ID in the combat definition were replaced.

A strike is a hand/tip/torso arc by phase, timed by combat content. Clips interpolated joints and sent the blade through the body between keys; StrikeTrackTests checks 120 points/phase. The cone matches active tip extension. Body poses are checked by hand/foot; mark range is not arm reach.

Katana 1.84 m: grip 0.5, blade 1.31, plus guard; sheath 1.34, tilt 75°. Two 0.25 hands require this grip. The user rejected a 1.37 sword with overlapping hands. Do not shorten without reviewing hands/asking. Old radii 1.63–1.66 belong to old poses; tests enforce current ones.

An ability starts/ends in guard. IsStowedInGuard: katana sheathed, bow not. An empty hand does not rotate by the hidden blade. A kick takes its foot from the stepper and follows anatomical limits. Parry draws the blade and is checked over the whole segment.

Combos cost no stamina; held LMB continues but does not start them. Accepted on 2026-09-01; the user rejected an aggression cost, single-slash advantage, and long finisher pause at this stage. **Revisit:** with the combat model when mobs cannot be click-spammed, or with a second weapon.

<a id="сборка-кадра-гуманоида"></a>

## Humanoid frame composition

Agreed on 2026-10-11. The composer is the project's only animator. Develop it on humanoids, then move creatures to it. Rebuild the pose from rest every frame. Layers run in fixed priority order and return a weighted target per bone or nothing. Weight 1 covers lower poses; weight 0/no target leaves them; rest pose is fallback. Damage lean/head sway are additive at their positions in the same list. Set bones root-to-tip (weapon hand before second hand), so layers read already placed parents and need no separate kinematics. If a layer needs the full lower pose (climbing chooses lean from real-shoulder reach), the composer first builds lower layers, the layer computes on that draft, then the whole frame is composed. The stepper is a pose with the same interface. Pose order is an Inspector-editable list in settings; bone order remains code because it follows armature hierarchy. Pose state uses client objects, not ECS components: cosmetics have no replication/rollback.

**Reason:** four layers repeated bone capture/restore, requiring strict reverse removal order. That order was broken (likely neck-turn leakage from water → wall). A shared snapshot with corrected order, the cheaper option, would keep the same scheme until tracks. **Cost:** migration touches all layers; swimming/glider/seat transition values may shift and need visual acceptance. **Revisit for:** blending in parent axes or IK chains.

**Goblin and player (2026-10-11):** the bow aims by rotating the whole pose around the shoulders onto the launch line in pitch/heading, including vertical aim. Bow pose weight follows ticks like strikes, without an exponential tail. The user chose this from two old options so all archers share one path.

<a id="дорожка-позы"></a>

## Pose track

Agreed on 2026-10-12 (Э4 of the [accepted pose system](../docs/milestones-done.md#система-поз-и-анимаций)). Add the full `PoseTrack` format immediately, including strike/bow fields (weapon direction/roll, tip arc), not during each migration: Э5 preview uses the final format. Torso height is a key field, not a code correction: preview shows it and any pose can crouch. Shared `PoseTrackLayer` plays tracks through native weighted composer targets: one path for seat, strikes, and bow. Only layers needing the full lower pose (climbing, swimming, glider) act over a composed draft. Torso leans from the pelvis, so one format expresses seat (pelvis −32°, torso 0°) and strike (pelvis 0°, torso 32°).

**Cost:** seat transition frames shifted (torso leans back earlier because the composer blends under an already tilted pelvis). StaggerThenDeath, GlideIntoStaggerSeat, and GoblinStagger baselines were rerecorded after visual review. Limb-length clamping moved from blended point to target: the old seat pulled a straight arm abruptly on frame one (34 cm in StaggerThenDeath). Keys use normal-height points through `PosePoint`; old goblin seating used player height.

**Preview (2026-10-12):** the window plays a track's actor through the real frame runner, not the track alone. Tracks have no durations; standalone playback would create a second path beside gameplay. Cost: the window cannot show an unbound track. Э6 preceded Э5 so preview used actual phases without a temporary strike adapter.

**Preview contract (user choice on 2026-10-15, R24, option 1; implemented):** `IPosePreviewStand : IDisposable` combines Root/Pose/PreviewFrame/Tick/RunFrame(startTick). `PlayerPosePreviewStand`/`GoblinPosePreviewStand` wrap existing `HumanoidPoseStand`/`GoblinPoseStand` unchanged. `PoseTrackPlay.CreatePreviewStand(IWorld)` is abstract; player/goblin bases create their own stands. `PreviewFocusHeight` provides 1/0.7; `IsBow` defaults to false, true only for `PlayerBowPlay`/`GoblinShotPlay`. Runner owns one stand and reads metadata instead of repeating Player/Goblin/Bow lists. Cost: an Editor contract/two adapters. Prepare/rebuild/settle/startTick, body assembly, cleanup, and root ownership remain unchanged.

This organizes Editor preview, not game pose playback. Runtime/network/assets/balance stay unchanged. `PlayerMotionPlay` with an attack keeps IsBow=false. The narrow `PlayerTrackPlay` weapon-toolbar check, motion enum, and `PoseClimbCourse` remain local. All available plays' baselines, checks, and user acceptance on 2026-10-15: [R24](../docs/plan-code-rework.md#r24-расширяемость-контента-и-источник-баланса).

**Window editing (2026-10-12):** the user chose a compact phase/part/key panel over a full Inspector. Fields/handles edit one source `PoseTrack` through `SerializedObject` with Undo; the window shows every use of a shared asset. Weapon direction uses heading/pitch sliders and separate roll. Angles convert to the existing direction vector; no new runtime format. `Revert saved` restores the whole track to its last disk save and keeps unsaved edits in Undo. `Save track` sets a new restore point. Choose weapons from actual action owners: body abilities/seat allow any weapon or empty hands; drawing actions require melee. Bow handles define authored direction, not the mesh's physical tip. New weapon geometry needs a separate decision.

<a id="циклы-и-смешивание-поз"></a>

## Cycles and pose blending

Agreed on 2026-10-12: extend the shared track format with exact analytical cycles and pose blending at once, rather than a separate limited glider migration. A cyclic phase has a base key and point/angle channels: their own clocks, sin/cos, frequency, phase shift, and different positive/negative half amplitudes. The shared sampler blends paddling/crawl by speed; preview reads the same sampler. Shoulder/pelvis/body-turn/bar anchors, anatomical scale, ankle pivot, and reach-clamp location are part of the shared placement contract. Owners manage cosmetic clocks, weight, and lean; the same composer outputs the final pose.

**Cost:** a wider format/validator/window; normal one-shot tracks keep previous sampling. Preserve swimming/glider appearance: do not replace sine with arcs. Clamp swim hands after blending, ankles before it; legs keep paddling during attacks. **Check:** unchanged baselines, cycle/blend/anchor tests, both armatures, window modes. **Revisit for:** motion not expressed by these channels/anchors.

At the user's request, the same task moved glider into a separate `GliderModel` prefab. Child points define grips; tracks store grip offsets. Model owns mesh/material; pose owner sets position/scale; `GliderWing` opens span. Replacing the model needs no track rewrite. Old geometry moved to assets with unchanged values.

**Pulse (user, 2026-10-17):** troll pulls a stuck club with two sharp jerks; a full-phase sine gave one slow motion. “The same sine, with zero intervals between waves” became a third waveform, `Pulse`, with period share. Two phase-shifted channels give different jerk strengths.

<a id="переходы-лазания-на-дорожках"></a>

## Climbing transitions on tracks

Agreed on 2026-10-12: migrate pull-up/cornice crossing together, preserving appearance. Shared tracks separately define point/angle clocks, movement range, and exact Linear/SmoothStep shape. Owner supplies actual rise/progress shares or a smoothed transition. Start/end keys may use different frame anchors. Explicit data defines return to the lower pose without support and head-only rotation without neck.

Support search/memory, surface limits, reachable lean selection, and ceiling clearance remain code geometry. The shared draft captures the lower pose once so repeated reach checks do not blend weight again. Preview gets motion from the normal player step or mob systems in an isolated world; it does not copy transition formulas. **Cost:** more clock/anchor data. **Check:** unchanged baselines and old placement snapshot, reverse scrubbing, real grips/ceiling. **Revisit:** when the transition pattern or support rules change.

<a id="выпуск-тетивы"></a>

## Bowstring release

Agreed on 2026-10-12: after release, the string independently travels from its last draw point to straight in one tick. Hand follows Release/Recovery independently. Store draw point in bow-local axes; progress uses the same phase clock as pose. Show the nocked arrow only in Draw/Hold; gameplay emission tick stays unchanged. Instant reset is simpler but hides full travel. Following the hand stretched the string after firing and made recovery a slow release.

**Cost:** string/arrow visibility baselines change; bones/tracks do not. **Revisit for:** post-release string oscillation. Regression: `BowStringReleaseTests` for player/goblin.

<a id="камера-и-голова"></a>

## Camera and head

Cursor is locked. Mouse rotates, wheel changes distance, Escape releases, click relocks. WASD is camera-relative; yaw/pitch travel in the command (pitch added on 2026-08-26 for ranged weapons).

Free mode: body/head follow movement, not camera. Combat: body follows look yaw, head has bounded yaw/pitch, camera sits at right shoulder with smooth transition, no lock-on. Camera permits −80°/+75°; neck is more limited. Torso chain positions the head; head layer rotates it.

BodyYaw is unwrapped and reconciled: a quaternion would lose full-turn direction. Derive Rotation from it; derive back only on creation.

Free distance/smoothing: CameraSettings. Combat values: server CombatAimParams. Actual camera/crosshair: [combat.md](combat.md).

<a id="походки-и-полёт"></a>

## Gaits and flight

**Creatures on the shared composer (2026-10-13):** the user chose wolf then bat migration. Both use shared IPoseLayer/PoseFrame/PoseComposer without fake human proportions. CreaturePose advances clocks once before composition; query never changes them. Imperative CreaturePoser and old Apply/Restore additive removal were deleted. Local overlay targets inherit parents. Explicit memory holds torso, swim blend, and last head/leg-root turns after winged flight ends. Final seat protection stores the whole draft in parent axes; reapplying world feet would cancel the lift. Death holds a frozen frame: the composer removes live Stagger; for winged bodies it restores leaf feet and the last wingbeat without Advance. At the user's request, the inner wing gap shrank with RootPitchDegrees = −15° at the shoulder before wingbeat, fading with fold, without mesh/armature changes. **Cost:** explicit held-pose memory and another whole-frame pass for blended support protection. **Revisit for:** new support chains or corpse-pose rules.

**Stepper split (2026-10-13):** the user chose two stages: foot/girdle memory, then a scenario state machine with a shared animation interface. FSM inside shared FootPlacement preserves the creature path. StepperLayer sends queries to active Ground/Air/Landing/StepUp through IPoseLayer. Memory, queue, and calculations are shared; foot states/girdle hops are independent. Landing continues the ground queue on the contact frame or changes the pattern. DodgePoseShare enters after BodyMotion; targets are not cached early. **Cost:** explicit transition priority and retained all-leg passes. **Check:** full before/after memory/trajectories, transitions, pure query, in-game movement.

**Biped stepper on a shared cycle (2026-11-06):** after repeated unnatural steps from the reactive stepper (a foot steps once it drifts, then clamps against its partner, with patches for turns, strafing, and catch-up), the user chose to replace the biped core with Johansen's semi-procedural model (thesis "Automated Semi-Procedural Animation for Character Locomotion", Unity Locomotion System): one cycle for both legs, footprints predicted at mid-support from the smoothed body path and turn, re-aimed during the swing, legs parked at a stop. Option C: humanoids first, judged by eye only; numeric thresholds tuned to the old core were deleted, hard invariants kept. Strafing (user 2026-11-06, option A of three: side shuffle, smaller crossover, feet turned to the path): feet stay on their sides, the stance widens with the sideways step, and sideways cadence rises (about 7–8 steps/s at 4 m/s); a first version that separated feet across the path read as crossing and teleporting. Step-ups (user 2026-11-06, option A): climbing happens inside the cycle; the separate step-up scene (lead foot 0.15 m past the edge, trailing foot waiting) was deleted, because it left the trailing foot up to 1.9 m behind. Creatures (user 2026-11-06/07): one `GroundStepper` for every walker instead of a separate quadruped stepper; wolf girdle hops kept outside the cycle; a new gait takes over at the first leg's lift after the old gait's due legs lift on its beat (an instant switch moved one hind paw half a cycle later and dragged it; waiting for a fitting moment never comes when pairs swap). Tests that started at full speed or jumped speed now drive the species acceleration, since mobs never change speed in one frame; tests tuned to the old queue were deleted, and the result was accepted by eye on 2026-11-07. The queue, planner, sideways layouts, and `IGroundStepper` were deleted. **Cost:** prediction smoothing adds a few frames of lag to landing points; snap turns are clamped by the travel heading and `MaxPredictedTurnDegrees`; creature strides use the reach almost fully, so the trot→bound switch near 4.5 m/s can drag a hind paw for a few frames ([debts](../docs/debts.md)).

2026-09-26: normal diagonal gait; fast gait only for quadrupeds, using front/rear pairs. Half the legs support. Species gait with three planted legs was removed; the algorithm permits other phases.

A same-phase group lifts together. First cycle is earlier/shorter by phase; body starts at full speed. A rear leg does not pass its front leg on the same side and keeps minimum spacing. This limit does not move planted feet.

6 steps/s at 6 m/s with pelvis 0.5 m was accepted as cartoon proportion. Do not change cadence separately from speed/model. M4 values accepted on 2026-08-27; reasons are in the locomotion log.

Wings are limbs; flight presentation is a pose mode: air uses WingMotion/FlightAttitude and tucked feet, ground uses folded wings/leg girdles. This supports mounts with legs/wings. Wingbeats follow time; steps follow distance. Client probe holds height over terrain. Network Bat server Flight currently holds constant spawn height and releases gravity on Stagger. Navigation/terrain following remain M7. Physical boundary: [movement.md](../rules/movement.md).

<a id="тролль-оглушение-и-метка-удара"></a>

## Troll: stun and strike marker

User choice on 2026-10-18: a stunned troll sits like others, but with its own seat track and −60° torso lean. Shared seating lowers the pelvis near ground. Troll has no legs; its seat is the wrap edge, and wrap/belly sank 0.66 m. Without penetration, the head stayed at ~3 m, nearly standing height. Lean lowers it to ~2.6 m behind the body. The user rejected “standing bent over, head forward” (like overhead-strike recovery). Stun boxes were captured from this pose. Rise after belly flop moved from recovery to hold at the same total length, keeping the lying box only while the head is near ground.

Strike marker is a client frame service driven by replicated action state/target-search volume, like interruption stars. No network message. Its flag is in the action presentation catalog entry; appearance is shared in the combat visual catalog. Contract: [combat-presentation.md](../rules/combat-presentation.md#дубина-тролля).

<a id="тело-в-чужой-руке"></a>

## Body held in another hand

User feedback on 2026-10-20: a thrown goblin lagged behind the troll's hand and hung behind its fist. The visible held body is placed at the holder's visible hand (user option “A”), not server position. Server motion/observer smoothing always lag a pose using the current tick. Server still owns body/boxes; the suspended holding point matches the visible one, differing only during lift. Stuck arrows likewise follow visible bones. Refined on 2026-10-20 (option “A”): before grab, the hand reaches the body wherever it stands, stretching beyond bone length, instead of moving the body toward the hand. Otherwise the hand closed aside while the body spent the whole lift catching up. Troll turns toward the goblin on the server, not through pose (choice on 2026-10-20). Rotation is server state used by boxes/throw heading; the goblin moves under the left hand. Turn speed stays unchanged; troll returns toward the target by heading lock.

<a id="косметика-боя"></a>

## Combat cosmetics

Response matters more than perfect agreement (user, 2026-09-01). Show hit feedback immediately; a few extra cosmetic ticks before death/defense arrives are allowed. Damage/state remain server-owned.

The number uses CombatDamage.FullAmount with DamageDealt/DamageTaken. A killing blow shows full strength, not remaining HP (2026-09-27). Stats arrive through replication. Confirmation corrects text without repeating flash/hit-stop/recoil.

A remote projectile starts at the **visible hand** and converges to the server arc in 0.15–0.2 s (decision on 2026-10-01, implemented on 2026-10-02; contract: [combat-presentation.md](../rules/combat-presentation.md)). Reason: server sends a projectile already caught up by shooter ping, while observers see a delayed shooter. At 50 m/s and 100 ms, it appeared ~5 m from the bow. A delayed time axis would launch perfectly but show damage before the arrow; rejected. Cost: fast initial frames. Owner projectiles are predicted and also start from the hand since 2026-10-02: simulation launches from chest, but the nocked arrow lay at the hands (user decision). Bow tilts by shot ballistics, not gaze, or an upward shot launched ~22° above the nocked arrow.

ProjectileVisualMessage sends an ID; CombatVisualCatalog supplies projectile model/zone appearance. No entry means no visual. Cosmetics stay outside combat hash.

User choice on 2026-10-15 (R24), unknown action visual diagnostics, option 1; accepted on 2026-10-15 (“okay, continue”). `ActionVisualPlayer.Show` keeps its local Prefab/VoxelBurst switch. Null is silently skipped; unknown types log `Debug.LogError` with `Unsupported action visual: {typeName}` and are not drawn. The goal is to expose unsupported visuals instead of silently skipping them. Cost: a diagnostic branch and coverage through real Show for concrete runtime Client `ActionVisualData` types. Coverage checks actual dispatch with empty payloads, not rendering or content validation. No registry/handlers for the two known branches. Data, network, simulation, assets, balance stay unchanged. Criterion: compile/targeted/full, without a separate visual scenario, builds, or session. Order/results: [R24](../docs/plan-code-rework.md#r24-расширяемость-контента-и-источник-баланса).

User choice on 2026-10-15, option 1: all flying projectile cosmetics stop at known voxels through existing `TryMoveFreely`, without local damage/sticking. Before server Rest, visible arrows passed through walls; hiding until reply would cause disappearance/reappearance. Cost: wait at contact for confirmation, with no extra timer and the same lifetime. Spawn resets waiting and may continue flight; Rest fixes position as before; Cancel removes it.

Client `ProjectileVoxelWorld` defines “known” walls. Within world height, solid blocks count only in resident chunks; unknown chunks do not use the Stone read fallback to stop flight. Outside world height, keep underlying world response (Stone floor/Air above), without residency. Create the wrapper once; Shared stays unchanged. A substep first clips its segment to the wall, then body finder checks only that segment: a body before the wall can stop it earlier; a body behind cannot be selected. Clear hand offset on stop. Server, keys, hash, and live assets stay unchanged; remove temporary diagnostics before final tests/build. Acceptance order/results: [R24](../docs/plan-code-rework.md#r24-расширяемость-контента-и-источник-баланса).

Ghost is gray and clips with **screen-space** interleaved gradient noise, up to 62% of pixels. Model-space patterns were tried but read worse; the user restored screen-space on 2026-09-24. The flicker that prompted the change came from an unremoved effect request ([determinism.md](../pitfalls/determinism.md)). Alpha was rejected due to queue/depth/sorting; clip works in shadows/depth.

Outlines use separate OutlineHull shells in the transparent queue. A main-shader pass was replaced because neighboring parts overwrote it. Expansion from mesh.bounds.center, not hard normals, preserves voxel corners. White means defense, blue parry, red-orange enemy DamageTaken buff via CombatMark; no extra flag. Cost: one extra draw call/part; one state by viewer priority.

User choice on 2026-10-28: lizardfolk have one fixed tail made of three rigid voxel sections, matching the user's Trove-inspired authoring examples; since the production transfer (2026-11-22) it is one permanent part on `Tail` with pieces on `TailMiddle`/`TailTip`, the same path as the wolf `Flame` tail. Add optional `TailMiddle`/`TailTip` slots to the shared rig and drive them in the existing Tail layer, preserving the original root behavior for wolf and wolf. Permanent race attachments reuse catalog part IDs rather than adding a tail selector or changing `AppearanceSet`. Horns, frill, and fins follow the chosen scale ramp (dark steps) and the derived light skin row; no separate horn color. Cost: two optional bones, derived tint groups, and validation of permanent attachments; no simulation, capsule, camera, or network-format change. Glide follows the composed torso axis; seating points the chain rearward with a small root slide up the back, avoiding the prototype's accumulated forward fold. Check fixed child joints, lag/return, standing/running/turning/seated clearance, and the accepted silhouettes in the editor.

User approval on 2026-10-28: explore the selected character portrait as separate 1/32 m voxel drafts in two palettes before replacing accepted race art. The study uses the existing VOX importer, shared rig/pose stand, character material, and Gameplay light; it does not create a second runtime assembly path or register draft parts in the catalog. Palette colors are baked into the draft voxels for exact source-color comparison. After visual selection, integrate the chosen geometry through the existing race generators and color-group workflow, then remove unselected draft assets when the user no longer needs them.

User palette choice on 2026-10-28: use the full Duel 256 as the common source for race skin/fur/scales, hair, eyes, and clothing. Select coordinated category subsets from that source; the earlier Duel 64 study is only a comparison. Subset counts and model replacement are not implied by this palette choice.

Detail-density choice on 2026-10-28: use accepted lizardfolk as the reference for all race revisions. Keep broad voxel forms and quiet color areas; omit the generated portrait's fine strand grooves and frequent one-cell ridges. The 1/32 m study grid and full Duel palette source stay agreed. Start by simplifying the human woman head and review it before redesigning the other heads.
