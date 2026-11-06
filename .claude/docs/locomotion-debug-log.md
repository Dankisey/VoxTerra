<a id="локомоция-симптомы-и-регрессии"></a>

# Locomotion: symptoms and regressions

Fix log, not current settings. Rules: [character-presentation.md](../rules/character-presentation.md). Decision reasons: [presentation.md](../decisions/presentation.md). Open work: [debts.md](debts.md).

- M4 was visually accepted on 2026-08-27; this covers M4 entries, not all later changes.
- Historical M4 run: 204 edit-mode tests passed. Another 26 regressions were added and compiled afterward. This does not claim those 26 ran then.
- M6 was accepted on 2026-09-29; werewolf/gallop on 2026-10-02. Remaining work and review conditions are separate.
- All numbers/test results below describe those fixes. Editing this log did not include new runs.
- Old `QuadrupedAssetTests` is now `WerewolfLegsAssetTests`; `QuadrupedLegAnimationSettings` is now `WerewolfLegAnimationSettings`. The debug quadruped was removed on 2026-10-02.

<a id="пропорции-и-ik"></a>

## Proportions and IK

Intermediate limb segments are invisible: head, torso, hands, and feet are separate parts. Invisible thigh/shin rotations need no IK; endpoint reach limits are required and implemented explicitly in `FootStepper.ConstrainedToJoint`.

Revisit IK when visible thighs/shins appear. The custom limiter is scene-free to test and needs no package; its cost is custom code instead of standard `TwoBoneIKConstraint`. Original references: [weaverdev](https://weaverdev.io/projects/proc-anim-tutorial/), [Little Polygon](https://blog.littlepolygon.com/posts/loco2/), [Overgrowth](https://www.youtube.com/watch?v=LNidsMesxSE).

Historical geometry after the 2026-08-30 change; current sizes/required relationships are in the rig rule.

| Dimension | Meters |
|---|---|
| Model height / art voxel | 2.0 / 0.0625 |
| Ankle / knee / hips | 0.125 / 0.3125 / 0.5 |
| Shoulder / side offset / head bottom | 1.125 / 0.15625 / 1.25 |
| Hips → ankle | 0.375 |

Legs are 25% of height, torso 31.25%, head 37.5%. Moving from 27→32 art voxels scaled values by 32/27 and snapped to the grid; hips then rose 0.375→0.5, knees 0.25→0.3125, torso shortened 14→12 layers. Shoulders/hands stayed in place.

<a id="стопы-опора-и-очередь-m4"></a>

## Feet, support, and queue: M4

All table entries were visually accepted in M4. Test names and old numbers are history for each fix.

| Symptom | Cause | Change | Check |
|---|---|---|---|
| Legs lagged, especially sideways | 0.8 m reach for a 0.1875 m leg; limits unrelated to rig | `CharacterProportions` derives limits from rest pose and shares | Later reach checks |
| Foot above body during fast falling | Air target/limiter used feet as origin | Air target points down from hips; final clamp keeps feet below hips | `FastFall_KeepsFeetBelowTheHip` |
| Foot dropped into a lower neighboring column | Center probe saw a lower block while the 0.8 m AABB stood on the upper one | Support uses `root.y` and simulation grounded flag; `MaxFootGroundDrop` 0.4→0.06 | `StandingOverALowerColumn_KeepsFeetApartAndOnTheBlock` |
| Feet merged on takeoff/landing | `sqrt(leg²-drop²)` budget reached zero and collapsed both axes | Preserve stance half-width budget; `SeparateFeet` safety | `JumpAndLanding_NeverMergeTheFeet`, `Strafing_NeverMergesTheFeet` |
| Landing had no impact | 1.2 m probe declared ground early; 0.28 s crouch ended in air | Start crouch from simulation Grounded | M4 acceptance |
| Legs moved sideways instead of forward | Future home target clamped from current home; limit ignored direction | Clamp from future home; reach uses ray intersection with reachable region | Side/diagonal checks below |
| Planted foot moved at 6.00 m/s | Step used all reach; waiting for the other foot pushed it outside limits | Gait uses 80% reach; emergency step bypasses delay/queue | Measured 0.00 m/s at checked speeds/scales |
| Landing snapped twice | Air toe 35° snapped to push-off 22°; one-time target used still-high Rig | `IsLanding` moves toe directly to zero, refreshes target, settles render height | M4 acceptance |
| Both feet lifted after jumping | Independent triggers bypassed delay; emergency step began about 0.08 s early | Shared queue/phase; handover no sooner than half-period | `LandingWhileRunning_LiftsTheFeetOneAfterAnother`: ballistic jump, at least 4 frames between lifts at 60 fps |
| Both feet lifted while turning in motion | Independent angular triggers | Turns use the same queue | `TurningWhileRunning_SpacesLiftoffsBySharedPhase`, 120° turning arc |
| A planted foot went behind the body while standing | At zero speed, 1.67 s period and 0.83 s neighbor wait allowed up to 180° drift | Use the more urgent linear/angular period, also for swing | `TurningInPlace_DoesNotLeaveAPlantedFootBehindTheBody`, 12°/tick limit |
| Feet held running pose too long after stopping | Slow half-phase delayed return by almost 0.5 s | Immediate sequential recovery: farther foot, then neighbor, with continuous support | `Stopping_StartsOneSupportRecoveryImmediately` |

The old landing check was falsely green: moving down 2 m in one frame exceeded `_teleportThreshold = 1` and reset the stepper. It was replaced with continuous ballistic flight. Separate landing targets without shared phase did not help; the next frame overwrote them.

<a id="боковой-и-диагональный-рисунок"></a>

### Side and diagonal pattern

| Symptom/measurement | Cause | Change and check |
|---|---|---|
| Leading foot should move outward; trailing foot toward center. Independent steps failed | Lift unrelated to the other foot | Shared phase, leading foot first. `Strafing_StartsWithLeadingFootAndThenAlternates` |
| Right target 0.204 m with 0.504 available; left −0.590 m | Future hip position clamped by current position; neighbor boundary used old world point | Predict hips at swing end; leading foot to side limit, trailing to center. `Strafing_PlantsLeadingFootOutwardAndPullsTrailingFootTowardMidline` |
| Planted shift per frame: strafe 0.125/0.144 m, diagonal 0.105/0.054 m | Too little reach, neighbor clamp shortened step, final separation moved support | Fast layout reserves spacing across movement. `LateralRunning_DoesNotDragAPlantedFoot`, 0.025 m/frame limit; visually accepted |
| Left longitudinal split −0.20 m, right +0.20; rear diagonals swapped foot order | Used longitudinal-axis sign rather than leg role | Leading behind, trailing ahead; diagonal follows body right axis. `SidewaysStepTargets_AreMirrorSymmetric` and 4 `DiagonalStepTargets_KeepLeftAndRightOrder` cases; visually accepted |

Historically, minimum separation rose 0.1→0.38 m. Later clamp/separation fixes are in the creature section below; the early “protect lateral budget” method is not the complete current limiter.

<a id="каденс-замеры-2026-08-30"></a>

## Cadence: measurements on 2026-08-30

At base 6 m/s the player has no acceleration; 1/2/4 m/s below are probe points. Current stat effects change `MoveSpeed`; the old “no modifiers” claim does not describe current combat.

<a id="до-исправления-периода"></a>

### Before the period fix

| Speed | Forward, steps/s | Sideways, steps/s |
|---|---|---|
| 6 m/s | 9.0 | 8.0 |
| 2 m/s | 4.25 | — |

The foot held the full 0.675 m limit. `2*usable/speed` assigned the whole cycle to support, although swing takes a share. With swingShare=0.35, the period must be `1/(1-0.35) ≈ 1.54` times longer. At 2 m/s, cadence was 4.31 steps/s versus a geometric limit of 2.80.

Solve the period exactly for three cases: swing share within bounds, or duration reaching the minimum/maximum tick count. Iterative approximation left the step 0.5% short of its limit and broke wide-layout selection.

<a id="перебор-пропорций-при-6-мс"></a>

### Proportion sweep at 6 m/s

| Hips, m | `_legReachShare` | Steps/s | Foot distance from hips, m |
|---|---|---|---|
| 0.375 | 1.8 | 8.00 | 0.64 |
| 0.4375 | 2.0 | 6.25 | 0.73 |
| 0.5 | 2.0 | 5.50 | 0.86 |
| 0.5 | 2.2 | 4.75 | 0.96 |

Selected 0.5 m hips and 2.0 reach, with arms unchanged. Hip/height ratio had changed only 18.5→18.75% while the model grew 18%; scaling alone did not fix short steps.

<a id="после-исправления-таз-05-вылет-20-usable-0717"></a>

### After the fix: hips 0.5, reach 2.0, usable 0.717

| Speed, m/s | Formula, steps/s | Forward | Sideways |
|---|---|---|---|
| 6 | 5.44 | 5.25 | 4.75 |
| 4 | 3.63 | 3.75 | 3.50 |
| 2 | 2.18 | 2.00 | 2.00 |
| 1 | 1.22 | 1.25 | 1.00 |

Side effect: wide side layout had used the frequency cap; fixing the period removed that trigger and the trailing foot slid. Selection moved to `IsGaitAtReachLimit`. Regressions: `StepPeriod_IsTheLongestThatFitsTheLegReach` (3 speeds), `Cadence_StaysBelowTheMincingThreshold`, side/diagonal sliding.

After reach tuning 2.0→1.85: stride 1.43→1.30 m, forward cadence 5.25→6.00, sideways 4.75→5.00, foot distance from hips 0.92→0.79 m. A shorter stride at the same speed raises cadence. Revisit the accepted pattern with speed or proportions.

<a id="старый-замер-m4-на-росте-16875-м"></a>

### Old M4 measurement at 1.6875 m height

Before the new rig/raised hips; not current values.

| Scale | Height, m | Forward, steps/s | Sideways | Sliding, m/s | Minimum side foot spacing, m |
|---|---|---|---|---|---|
| ×1.0 | 1.69 | 10 | 13 | 0.00 | 0.10 |
| ×1.5 | 2.53 | 8 | 8 | 0.00 | 0.15 |
| ×2.0 | 3.38 | 7.3 | 7.5 | 0.00 | 0.20 |

Reach then rose 1.05→1.8. Larger scale lowered cadence; a cap could not lengthen legs. Fast cadence was accepted as a cartoon convention; on 2026-08-30 it was revisited through hip height.

<a id="кисти-корпус-и-прыжок"></a>

## Hands, body, and jump

| Symptom | Cause | Change | Check/status |
|---|---|---|---|
| Upright body at constant speed | Acceleration-only lean; τ=0.12 filter swallowed its one frame | Constant speed lean; accepted 15°, later changed to 6° | `SteadySpeed_LeansTheBodyForward`; M4 entry |
| Hands like stones on strings, entering torso | Straight motion from feet, 2 mm clearance, world smoothing caused ~0.3 m side lag | Bind to shoulder/hips, torso clearance, local offset smoothing | `Standing_KeepsHandsBesideTheBody`, `Running_NeverPullsHandsIntoTheTorso`, `Strafing_KeepsHandsOutsideTheTorso`, `HandSwing_RaisesTheHandAtTheEndsOfTheArc`; M4 |
| Head/body rattled | Up to 12 steps/s: 6 Hz roll, 12 Hz hips | Temporal sway filter | M4 acceptance |
| Moving body ignored look | Standing 45° dead zone applied while moving | Movement then set heading instantly | `Moving_SnapsTheBodyToTheLook`; historical simulation fix. Current free/combat turning: `movement.md` |
| Capoeira folded hips below ankles | Human clip required unreachable crouch | Then clamp hips after Animator with `MaxCrouch = 0.12 m`, preserve horizontal/rotation; 3 regressions | Historical clip acceptance. M6 removed Avatar/Animator/clip; do not restore this layer |
| Running arms looked like walking, with no cross-body motion | Pendulum lifted hands at both ends; `_handArcRise=0.45` only changed amplitude | Second pose higher/ahead of shoulder; metric offsets, speed blend, torso clearance last | Old `BodyMotionTests` check torso/hips; arc feel needs a separate visual check |
| All jumps rolled the same way | Gait phase repeated at landing | Alternate roll sign on real takeoff; separate frame clock for breathing | `ConsecutiveTakeoffs_RollTheBodyToOppositeSides`, `Standing_BreathesAndMovingDoesNot`, `Airborne_RaisesAndSpreadsTheHands` |
| Roll returned during flight | Decaying impulse added to continuing gait | Hold roll through flight; fade gait by air share. Only above 0.25 full speed (`MIN_JUMP_ROLL_SHARE`); only these jumps change turn order | `JumpRoll_HoldsForTheWholeFlight`, `StandingJump_DoesNotRollTheBody`; updated `ConsecutiveTakeoffs_RollTheBodyToOppositeSides` |
| Hands flew away from shoulders | Independent offsets reached 1.58 length: 0.67 m at ArmReach=0.425 | `BodyMotion.WithinArmReach` cuts excess without stretching a bent arm | `ArmLongerThanTheReach_IsShortenedKeepingItsDirection`, `ArmWithinTheReach_RemainsUntouched` |

Initial running-hand set: drop=0.55, forward=0.3, length=0.55, rise=0.12, sideways=0.25 of arm length. Tuning/limiter changed values:

| Setting | Historical change |
|---|---|
| `_runHandDropShare` | 0.55→0.66 |
| `_runHandForwardShare` / `_runSwingLengthShare` / `_runSwingSidewaysShare` | 0.3→0.14 / 0.55→0.32 / 0.25→0.18 |
| `_runLeanDegrees` | 8.78→6 |
| `_airArmSpreadDegrees` / `_landingArmSpreadDegrees` | 12→26→16 / 18→26→20 |
| `_airArmLiftShare` | Added 0.35, then 0.26 |
| `_jumpRollDegrees` / τ | 7→4 / 0.22 s |
| Breathing | 4 s, hips 0.014 m, hands 0.05 arm length; fades with movement/flight |

With 0.2586 m hand side clearance and 0.28 m drop, only ~0.19 m free reach remained. Fixed the anti-phase test: compare hands to each other, not their signs relative to feet; both are forward in the running pose.

<a id="снимок-настроек-конца-разбора-2026-08"></a>

### Settings snapshot at the end of the 2026-08 investigation

History, not the current source of numbers. M5 split settings; now read `Settings/Characters/CharacterAnimationSettings.asset` and child `Animation/` assets.

```text
_stanceHalfWidth 0.2        _minFootSeparation 0.38     _maxFootSideways 0.65
_legReachShare 1.85         _footClearanceShare 0.35    _armReachShare 0.85
_handClearance 0.35         _maxStepsPerSecond 12       _stepReachUseShare 0.8
_minStepsPerSecond 1.2      _minStepLength 0.08         _stepLeadShare 1
_flightThresholdShare 2     _swingShare 0.35            _swingArcHeight 0.08
_maxFootGroundDrop 0.06     _maxFootRise 0.1            _groundSettleTimeConstant 0.04
_handSwingDegrees 48        _handArcRise 0.45           _handTimeConstant 0.02
_runHandDropShare 0.66      _runHandForwardShare 0.14   _runSwingLengthShare 0.32
_runSwingRiseShare 0.12     _runSwingSidewaysShare 0.18
_bobHeight 0.05             _rollDegrees 5              _swayTimeConstant 0.09
_runLeanDegrees 6           _maxLeanDegrees 22          _airTuckShare 0.72
_airArmSpreadDegrees 16     _landingArmSpreadDegrees 20 _airArmLiftShare 0.26
_breathSeconds 4            _breathHeight 0.014         _breathHandLiftShare 0.05
_jumpRollDegrees 4          _jumpRollTimeConstant 0.22
_maxCrouch 0.12
```

At normal 6 m/s, intermediate-speed blends were safeguards; current stats can change speed. `_maxStepsPerSecond` is used in turns and is not dead.

<a id="пояса-существ-развороты-и-опора"></a>

## Creature girdles, turning, and support

| Date/symptom | Cause | Change | Historical check |
|---|---|---|---|
| 2026-09-05: planted shift 0.077 m while strafing, limit 0.025 | `sqrt(horizontal²-lateral²)` forward budget dropped abruptly 0.237→0.16 near the side limit | Compress horizontal proportionally; `ShareOfSeparation` assigns separation to swinging foot | Both `FootPlacementTests.LateralRunning_DoesNotDragAPlantedFoot` cases, including former strafe failure; 424/424 tests |
| 2026-09-26: rear supports jumped 37–47 cm when crossing | Swapped `SeparateFeet` shares moved both planted feet halfway | Correct swinging foot; two planted feet wait for angular step rather than slide to restore order | Maximum 0.47→0.07 m; biped bit-identical in 9 scenarios |
| 2026-09-28: foot permanently partly inside support | Render reset smoothed progress each frame; τ=0.04 at 60 fps closed only one third of the gap | `FootState.SettleHeight` accumulates height until next planting; logical point stays fixed | `FootPlacementTests.PlantedFoot_SettlesOntoSteadySupport`: ≤ 0.01 m after 10 frames, previous error 0.496 m. Step penetration was 0.6 s, now 5–6 frames; flat running/jumping bit-identical |
| 2026-09-29: follow stuttered near slow player | Full speed/stop from millimeter differences switched gaits | `CreatureDebugMotion`: 8 m/s² acceleration, braking over 2 m, restart gap 0.75 m | `WerewolfLegsAssetTests.FollowingASlowlyWalkingPlayer_DoesNotStutter`. Over 12 s at 1 m/s target: 146 starts/stops and gait changes→7 switches and 0 gait changes; speed jump 5→≤ 0.13 m/s/frame. At 2 m/s target, 358 switches before fix |

**2026-10-13: wolves rotate around Y while falling.** The server turned by Direction/MobLookGoal without support; bite startup separately changed heading. Under the agreed MobTurnRules, ground creatures hold heading until support returns; bite locks the same LockedYaw. Before fix, 6/10 new tests failed; afterward 10/10, full suite 2131/2131. Full-server-tick 5 m fall: 18 air ticks, 10 with path intent, heading delta 0. Turning unlocked on landing tick. **[visual]:** repeat the fall in-game.

Settling tests use fixed support. While root height changes, bound support also changes and frame smoothing may lag.

<a id="разведение-лап-на-медленном-развороте-2026-09-28"></a>

### Paw spread during slow turns, 2026-09-28

Debug driver: 180°/s, up to 10% speed. A paw moved 0.71–0.83 m from girdle center with stance 0.19 and side limit 0.35. Of 900 frames, paws exceeded 0.4 m in 58–65 at 1.2/2 m/s and 128–162 at 3.5; almost as many at 90°/s.

Causes/fixes for offset girdles:

- Biped diagonal split triggered on every curve; rear paw stayed at 0.46 m after a turn. Caller sets `StepLayout`; offset girdles use `WithoutDiagonalSplit`.
- Girdle tangential speed was 1.6 m/s while root was 0.2. Linear period 1.7 s rather than angular 0.33 added 0.3 m to the target. Plan home/girdle at mid-support pose, use chord lead and current-tempo half-step.
- Neighbor's current point drifted under the belly and pushed every paw outward. Use its home in the same predicted pose as the boundary.
- A paw beyond reach or under its neighbor takes an emergency step but respects the airborne-leg cap; otherwise the entire phase group lifted and all four paws flew.

After: 11 wide frames at 1.2 m/s, 0 at 2, 24–58 at 3.5. Worst span at 2 m/s: 0.37–0.44 m. Circular stance stayed 0.19 instead of shrinking to 0.13.

`WerewolfLegsAssetTests.TurningOnTheSpot_KeepsPawsUnderTheirGirdle`: 1.2/2 m/s, ≤ 20 wide frames; previously 65/58. Biped unchanged. This entry then awaited visual checking; M6 was accepted 2026-09-29, werewolf follow-up 2026-10-02.

Rejected by measurement: tempo from side reserve, separate girdle half-step, or fastest-support speed added no benefit beyond emergency steps. Swing 6→4 ticks helped little and changed the accepted straight gait.

<a id="доля-воздуха-и-потолок-частоты"></a>

### Air share and frequency cap

- Stairs, 2026-09-26: all paws airborne for 44–62% of travel at 5 m/s, 1–10% at 1.2; slow suspension was more visible. `WerewolfLegsAssetTests.Stairs_FeetKeepLanding` uses 5% at 1.2 and 60% at 5 m/s. Do not tighten without a visual complaint.
- 12 steps/s cap measurement, 2026-09-28: linear `StepPeriodOf` never capped the 6 m/s player or 1.2–5 m/s creature.
- Player turn at 720°/s: angular `GaitPeriodOf` capped 599/600 frames; running with 360°/s: 409. Without the cap, 0.083 s period produced 24 steps/s.
- One-leg limit of once per 2/12 s (`TryStartStep`) rejected 219–254 attempts for players and 20 for creatures turning at 3.5–5 m/s. Keep cap 12 for turns; `LegAnimationSettings` tooltip/comment clarified.

<a id="волколак-малые-поправки-галопа-2026-10-02"></a>

## Werewolf: small gallop corrections, 2026-10-02

**Cause.** A debug-driver heading jump was extrapolated across the next step. A 2° correction became 120°/s; extending over 0.3 s turned it into 36°. A 3° correction became 180°/s; its 0.33 s angular period temporarily beat linear 0.43, spreading paws and disrupting tempo.

**Fix.** `SteadyTurnTracker`, τ=0.1 s (LegAnimationSettings default, not stored in the asset): use the smaller absolute smoothed/instantaneous speed, or 0 for opposite signs. Only sustained turns extend into multi-girdle planning/tempo; stopping ends extrapolation immediately. Biped tempo still uses instantaneous turns.

Rejected diagonal hypothesis: offset girdles already disable split. On a straight 37° course, the diagonal flag stayed on for 451 frames, but stance 0.375 m and steps every 26 frames were stable. A 10° threshold did not fix width, restored up to 0.08 m/frame drag, and changed the accepted player pattern.

Historical probe: real code/settings, “toward aim”, correction sign changes every 0.5 s, 5 m/s, 6.5 s after acceleration. Wide means girdle width over stance by one third; rhythm is one paw's interval spread.

| Correction | Wide frames before | Rhythm before, frames | After | Rhythm after |
|---|---|---|---|---|
| 1° | 28 | 3 | 0 | 2 |
| 1.5° | 57 | 12 | 0 | 2 |
| 2° | 66 | 13 | 0 | 2 |
| 3° | 20 | 8 | 0 | 2 |
| 5° | 66 | 10 | 19 | 3 |

At 3.5 m/s with 1.5–3° corrections: wide frames 93–238→0; width 0.59–0.70→≤ 0.46 m for stance 0.375. Before fix, 64–70 lifts over that segment versus 60 straight.

`WerewolfLegsAssetTests.GallopWithSmallCourseCorrections_KeepsStanceAndRhythm` checks 1.5°/3° at `Wolf.asset` speed: ≤ 5 wide frames and spread≤ 4. Before 57/12 and 20/8; after 0/2. Player probe remained bit-identical: forward, both sides,6 diagonals,37° world angle, 12°/tick turn, arc, weaving, jump.

τ tuning:0.05 s left spread at 3°;0.15/0.25 produced 16/22 wide frames at 1.2 m/s against limit 20. At 0.1: 13 versus previous 11. `Walking_DoesNotDragPlantedFeet` on a 1.2 circle: worst shift 0.0089→0.0095 m/frame, limit 0.01.

**Status:** gallop visually accepted 2026-10-02. At corrections≥ 5°, a planted paw still holds its old side position until next step. Retarget during swing only after a separate complaint; see debts. This geometric delay is not claimed fixed.

<a id="крылья-и-модели-2026-09-29"></a>

## Wings and models: 2026-09-29

| Symptom/request | Cause | Change | Check/status |
|---|---|---|---|
| Bat looked like a bird | Equal folding both directions, speed-based nose down, flat membrane, stepper tucked feet | `WingMotion`: extended downstroke to 50°, upstroke folds elbow/hand palm-up. `FlightAttitude`: nose 30° stationary/5° at 5 m/s, head 80% level; feet back 70°→45°, outward 20°, following wings; stepper does not drive them in flight | `WingedAssetTests.UpStroke_FoldsTheWingCloserThanDownStroke`: upstroke reach≤ 75% downstroke. Resemblance needs visual checking; M6 accepted |
| Flying-fox shape/colors | Plates without fingers/edge | `build_winged_parts.py`, 3 cm voxel: muzzle, eyes, ears, mantle,3 fingers, jagged membrane with edge/claw, membrane between separate feet; no leg parts.4 flaps/s hovering for the large model | M6 acceptance; shape/flight references in presentation decisions |
| Cube World/Trove player | Needed face/hair with existing grip dimensions | `build_character_parts.py`: gray tintable main parts, skull 10×10×11, relief/ears/nose; attached face with 2×3 iris/highlight, hairstyle№8. Torso 12 layers; head width up to 12 voxels | Main geometry retained; appearance accepted in M6 |
| Flat hair / hair constrained by collisions | Thickness 1→2 voxels made an overhang; upright tufts looked spiky | Skull-shaped dome, smooth thickness, strands backward. Attachments may exceed shape width; main parts may not | `Validate_WideAttachment_Passes`; M6 visual fix |
| Striped hair color | “Empty below” darkened every thickness step while top shading brightened it |3 tones: light crown, base, dark lower edge/occasional strands; no neighbor-generated gradients | M6 visual fix |

Eye-edge whites were rejected because eyes looked crossed. Face has its own colors and 3 cm voxels; main parts use slot color. Trove guidelines: head about 10×10×10, no noisy gradients or corner-only voxel joins, colors no darker than 10/10/10. Detailed sources/reasons are in presentation decisions.

<a id="посадка-stagger-и-опоры-мыши-2026-10-02"></a>

## Bat Stagger landing and support, 2026-10-02

- The user saw a nearly horizontal player torso at 58° tilt. CharacterStaggerPose now uses 32°, hips 0.09375 m, TorsoHeightShare = 0.82; hands closer to body (±0.28 m, 0.36 m back). Soft shortening of torso segments and shoulder vertical offset lets short arms reach support without extreme lean. RestorePose also restores UpperChest. Regression measures torso tilt below 40° and actual hand-mesh bottom near the ground, not just the bone.
- The old bat ground pose crossed wings and suspended its body. GroundWingSupportPose solves support by rotating upper/forearm segments with elbows up, spreads hands to ±0.58 m, and places each mesh's bottom on the ground. Rear feet support the body; RestoreFeet restores their original local pose before flight. General body clearance excludes these support meshes; roll reduced from 18° to 6°.
- Server Flight and existing voxel collisions drive network Bat flight. Live-host measurement: Y 75.5→74 during Stagger, return to 75.5 with error 0 by tick 90. TargetHeight is fixed at creation; terrain-relative height remains undecided.
- Measure geometry after CreaturePoser / LateTick in the actual rendered frame. OnPostTick may still see the previous pose on an already moved server root; an intermediate negative gap does not prove visible penetration. An old probe before final wing support measured 94 ground frames, 60 settled, minimum own-mesh gap 0; the final new-pose probe is below.
- A live probe after 816/816 tests found real penetration during early landing: rendered gap −0.1011734 m. This measured a rendered frame, separate from old intermediate OnPostTick data. KeepTransitionAboveGround now clamps final partial-pose parts after support; stores floorY only when Grounded && !IsFlightRequested, then uses the old floor after takeoff while GroundWeight > 0. The lift clears with FlyingStagger; full GroundWeight == 1 pose is unchanged. ResetStaggerPose clears live layers before death.
- Repeated render cycle at floor Y 74: 292 ground, 235 settled, 139 recovery frames; min ground gap −0.000007629 m (float), min recovery gap 0.0 m, max contact error 0.000007629 m. Distal wings stay on opposite sides, ≥ 0.429737 / 0.434302 m from center. Final height/pose/head weight errors 0. Targeted Bat 10/10 in 0.90 s, character 11/11. Early penetration is closed; complex terrain and a second client remain unchecked. User accepted player/bat appearance on 2026-10-02; final full run/build are in the M7 plan.

<a id="подъём-на-ступень-2026-10-04"></a>

## Step-up, 2026-10-04

- User: “the stepper does not handle auto step-up.” Cause: simulation keeps Grounded = false for 5 rise ticks, so the stepper played a jump: tucked feet, air hands, then landing. Foot support probe looked up 0.06 m, foot rise was capped at 0.12 m: it missed the ledge top; observers had no step-up state at all.
- Fix: replicate SteppingUp; HumanoidPoseDriver calls FootPlacement.UpdateSteppingUp; leading foot swings onto the ledge. First version left the other foot in a straight normal swing; trace found it in the block corner (y 11.83, z 3.09). A swing to support above MaxFootRise now goes up, then forward.
- Real simulation-step trace at 60 fps: right foot lands on frame 35, left on 42, no block penetration. `StepUpFootPlacementTests` 3/3; full EditMode 886/886.
- Second feedback: “hits the wall, then rises slowly”, “remove falling if movement stops”, stretch the leg for support. Step-up now starts early and finishes in its direction (movement.md). Traces: rear foot first lifted on frame 17 because 2.0 m stretch was insufficient, while leading foot landed only on 23: stretch 2.5 m, swing 0.15 s, allow leading stretch too. Rear foot then missed the ledge (edge searched above root, already upstairs) and jumped 2 m after rise (normal leg limit). Search edge from the foot's own support; apply stretch in the common limiter. A 0.3 m startup jump came from walking already pulling the foot; restart it at the rendered position. Final: leading foot lands on frame 19, rear holds support then lands on 28, without snaps. `StepUpFootPlacementTests` 4/4, `PlayerStepUpTests` 8/8; full EditMode 889/889.

<a id="зависание-у-угла-стены-m7"></a>

## Stuck at a wall corner: M7

On 2026-10-06, wolf #9 did not move for 300 ticks (101 samples) at `(56.45, 65.79999, 13.449)`: box clear, path successful, `Grounded=false`, `SteppingUp` kept `(-0.9999707, 0, -0.00765912654)` despite a changed path direction. Next point `(56.28334, 65.79999, 13.4477234)` was both blocked and supported; `TryRise=true`, rise speed 0. Step-up held the body without gravity and blocked the new direction.

`StepUpRules.TryContinue` now requires a clear box before moving onto support; blocked landing cancels step-up. Four `StepUpCornerTests` cases initially failed (blocked support, wolf/player motion); two clear-landing controls passed. After fix: **6/6**, **0.52 s**. Checked restored gravity/direction, no block penetration, identical 30-tick replay for mob/player. #9 separating over 24 m from the others follows dynamic membership rules; it did not cause the stop.

Full EditMode: **1327/1327**, failed/skipped **0**, **23.74 s**. `MobTestScene` isolates only faction on copies of real species: changing Wolf/Bat to Wildlife no longer alters chase-test conditions; real assets are retained. On a new host (seed 12345), the restored point had the same blocked support. Step-up cleared in **1 tick**; over **180 ticks**, the mob moved **4.70 m**, with **0** occupied samples. After Console seq 480, entering/leaving Play gave **0** new errors/warnings. Natural wall movement still needs visual checking.

<a id="боковой-бег-ожидающего-стаи-m7"></a>

## Side running while waiting for pack permission: M7

On 2026-10-06, the user saw diagonal side running during long wolf chases after backward retreat was added. `WaitForAttackActivityData` always set `LookAt`, both for 0.4 retreat and 1 approach: body faced enemy, not path. `AlignedShareOf` allowed full speed with separate look, so bypass segments kept the mismatch after normal turning.

`PackMoveFacingTests` measures real decisions, movement, and rotation: target 40 m away, clear side/diagonal segment, 30 turn ticks plus 30 observation ticks. Before fix, **3/5** failed: minimum body/movement dot **−0.202465564 / 0.577618122**, and switching retreat to approach left `WhileMoving=true`. Retreat from 2 m and stopping at 4 m passed. Now `LookAt` applies only to retreat; approach uses `LookAtWhenStopped`: **5/5**, **0.50 s**, dot ≥0.99, full-speed running without persistent side heading. Controls confirm retreat speed ≤0.4, facing the enemy during retreat/stops, and mode changes after a new decision. Long-chase appearance needs visual checking.

<a id="погоня-мышей-высота-уступ-общий-спуск-и-вращение-m7"></a>

## Bat pursuit: height, ledges, shared descent, and spinning, M7

2026-10-07 user feedback: bats changed height reluctantly, dropped from 3-block ledges, and circled ~10 m above the player, descending one at a time.

| Symptom | Cause | Fix | Test |
|---|---|---|---|
| Waiting bats ratchet upward | `WaitForAttackActivityData` targeted current height; steering/search added `GoalHeightOffset` 0.5 m to every goal with a live enemy. Every new path added +0.5 m | Flyer waits at `FlyingWaitHeight` 1.5 m above enemy; stops only when both distance/height fit. Body offset only for enemy goals (`FlightGoalRules`, `PathQuery.IsGoalAtEnemy`) | `BatPursuitTests.WaitingBats_SettleAtTheirWaitHeightWithoutClimbing`: before, 26.44 m from start 21; `GoalAwayFromTheEnemy_KeepsItsExactHeightWithoutTheBodyLift`: before, 26.30 m |
| Ledge: almost up, then down again | New path mid-climb started at the start column's support + hover, a descent. Running enemy requested a path every 10 ticks | First column uses max(start height, support + hover); A* does this after checking travel to the second column | `FlightNavigationTests.SurfaceLedge_StartAboveItsColumnDoesNotDescendBeforeClimbing` (direct/A*): before, 12.5 point from start 14.0; `BatPursuitTests.MovingEnemyBehindALedge_BatClimbsOverItDespiteFrequentNewPaths`: before, x 3.65 at wall |
| One-by-one descent in one column | Pursuit targeted the same enemy point; descent started above it. Point radius 0.35 m conflicted with 1.2 m personal spacing | Own approach point on the bat's side (`EnemySideFinder`, 1.2 m); accept vertical column within personal-space radius if vertical travel is clear | `BatPursuitTests.SeveralBatsAboveOneEnemy_DescendTogetherToTheirOwnPoints`: before, 1 of 4 descended in 300 ticks |
| Bats spin during ascent/descent | Vertical path sits over start XZ; personal spacing shifts body centimeters. Steering normalized the remainder; `Direction` crossed the turn threshold. `LookAtWhenStopped` does not apply in motion, so body followed noise and overshoot flipped it 180°. Waiting with stop distance 0 did the same over the final point | `SteerMobsAlongPathsSystem`: on a clear vertical segment within 0.35 m, or within 0.35 m of final point before reaching height, zero `Direction` and change height only. A 0.6 m radius (vertical acceptance radius) broke ledges: a bat in the next cell did not approach the column; every new path began by retreating (x 2.998 < 6) | `BatPursuitTests.SeveralBatsAboveOneEnemy_DescendWithoutSpinning`: before, 3921.9° / 566.6° / 363.3° / 3690.9° over 94 descent ticks; after, 25.6° / 18.3° / 27.4° / 19.4° (remaining approach to the vertical after pushes). `WaitersAtTheWaitDistanceButTooHigh_DescendWithoutSpinning`: 315.8° / 315.9° → 0.3° / 0.3°. `FlyerOverItsFinalPoint_ChangesHeightWithoutTurning`: without final-point fix, 135.0° → 0.0° |

Full EditMode 2026-10-07: **1784/1784**, failed **0**, 56.39 s. `BatFlightNavigationTests.MovingEnemy_ChangesFlightHeightAfterANewPath` now also updates the remembered enemy point, as a decision does. Pursuit appearance in Play needs manual checking.

After the vertical-spin fix, full EditMode 2026-10-07: **1788/1788**, failed **0**, 57.71 s. Proportional remainder approach without normalization was unnecessary: overshoot outside 0.35 m does not reverse heading. Pack descent appearance in Play needs manual checking.

<a id="хвост-волчьего-зверолюда-при-посадке"></a>

## Wolf beastfolk seated tail, 2026-10-27

The stagger seat lowered the tail root near the floor while the tail kept its downward pitch: vertex minima -0.374 m (short) and -0.493 m (bushy). TailMotion now adds BodyAnimationSettings.Tail.SeatedLiftDegrees by StaggerSeat.Weight through the existing composer, without a second smoothing lag. The user tuned the maximum to 85 degrees and accepted the resulting bushy ground overlap of 0.01357 m; short tail remains above ground. No mesh or attachment-position change. WolfTailPoseTests enforce a 0.014 m accepted overlap only for Bushy plus 0.001 m numerical tolerance, checking both genders through entry/exit. The three affected references change only Tail rotation; every other value matches exactly. Standing/running/turning samples are unchanged. Measurements: `Logs/Codex/2026-10-27/wolf-tail-85-checks.json`.

Animation principles: secondary motion follows the main pose; shared seat easing keeps entry/exit continuous; composer rebuilds from rest so rotation does not accumulate. [visual] final 85-degree seated silhouette and small ground overlap accepted by the user; live transition feel remains unchecked.

Lizardfolk follow-up, 2026-10-28: the three-part tail was perpendicular to the torso in glide; the seated root lift accumulated with child turns and folded it forward (rear reach -0.429935 m). TailLayer now reads the already composed torso axis for glide, points the seated chain rearward, and slides its root 0.125 m up the torso for clearance. Child joints and voxel volumes stay fixed. All six new endpoint checks failed before the fix; all eight endpoint/entry/exit checks now pass, plus both existing seated ground-clearance cases. Secondary motion follows the main pose through the shared composer and pose weights; rest is rebuilt without accumulated rotation. [visual] the user accepted the tail flight/seated correction on 2026-10-28. Reports: Logs/Codex/2026-10-28/lizard-tail-pose-before.json and lizard-tail-pose-after.json.

<a id="руки-иноходца-при-ходьбе"></a>

## Pacing arms while walking, 2026-11-04

Symptom: after walking and running became separate gaits, the user saw unnatural arm swings and a mincing walk. Cause: the hanging (walking) arm turned the hand backward for a positive swing, while the running arm moves it forward, so walking hands swung with the leg of their own side (left foot and left hand forward together at 0.80 m and 0.28 m). The old speed blend hid it: below 6 m/s the swing was small and mixed with the running shape. Fix: the hanging swing sign follows the running arm (`BodyMotionTests.LeftLegForward_SwingsTheLeftHandBack`). Mincing: the measured-gait step formula gave 1.0 m steps at 4.6 steps/s; the walk now uses its own relative step length 1.8 (about 3.2 steps/s, 1.25 m steps at the usable reach).

<a id="развороты-и-падения-двуногих"></a>

## Biped turns, falls, and run arms, 2026-11-04

Symptom: in turns, especially running, feet flew far out; in any fall they rushed to the center; running hands rose high, palm down. Measured on the real human stand: sideways foot offset from the body 0.24 m straight, 0.73–0.97 m in 45–720°/s turns (also 0.64–0.80 m with the old 1.15 walk step). Causes: (1) bipeds never used the turn path, so a target set 1.6 m ahead along the current heading ended about 0.2 m outside the arc; (2) `ClampedBesideOther` then pushed each next step out by the 0.45 m separation from a partner that had drifted outward, up to `MaxFootSideways` 0.77 m; with the turn path, the partner home was turned but not moved along the chord, so the inner foot was pushed 0.45 m inward; (3) airborne feet chased one point under the hip with τ 0.07 s, trailing 0.56 m at 8 m/s and losing the stride in 0.2 s; (4) hand rotation used heading only. After: 45/90/180°/s planted 0.31/0.45/0.60 m walking, 0.28/0.35/0.48 m running (geometry of a foot behind the hips on the arc alone gives about 0.40 m at 90°/s walking); swing ≤ 0.66 m. 720°/s mouse spins still reach about 1 m. Cadence after the agreed reference rule: walk about 3.0–3.2 steps/s, run 4.2. Tests: `HumanoidGaitStandTests` (7 of 8 fail on the old code).

<a id="резкие-развороты-и-подъём"></a>

## Sharp turns, falls, and step-ups, 2026-11-04

Symptom after the turn fix: in free mode a reversal left the feet facing back for a while, every direction change minced, quick forward-left/forward-right zigzags threw feet far out, a held jump at a one-block wall played the mantle, and the step-up rose like a lift without control. Cause: the free-mode body turns toward the move direction by `TurnToMovementRate` 20/s (90° in about 3 ticks), so the stepper saw turn rates above 1000°/s. (1) A swing set before the turn kept its old target and landed 1.1 m behind; (2) the arc prediction kept turning at the smoothed rate after the body had stopped, and also turned the travel direction, which had already changed; (3) the cadence follows the raw turn rate for bipeds, so each snap stepped at the fastest rate; (4) a partner left under the body by the turn pushed the next foot outward. Fix: the heading catch-up rules in `character-presentation.md` (catch-up with hysteresis: the slerp tail looked like a steady turn and re-planted feet 0.77 m out). Measured on the human stand (side = farthest sideways foot from the body): reversal 0.43 → 0.32 m, turned-away planted frames 8 → 2; quarter turn 0.77 → 0.24 m; zigzag every 0.67 s 17 → 11 steps, shortest stride 0.25 → 1.7 m, side 1.07 → 0.83 m; zigzag every 0.33 s side 0.90 → 1.07 m (worse; the body turns 90° faster than one swing). Measuring the travel turn rate from the rendered rig did not work: interpolated positions turn only at tick boundaries, so the rate alternated zero and double. Steady fast turns still mince: at 180°/s the angular period `2 × MaxFootYawDrift / turn rate` is 0.33 s (19 steps against 8 straight); a 45° limit while moving gave 12 steps but widened planted feet to 0.65 m and running swings to 0.77 m, and the user chose 45° (2026-11-04): `HumanoidGaitStandTests` turn limits are now 0.66 m planted and 0.8 m swinging. Step-up: the braking rise first started from a continuous-time distance and finished two ticks before the wall, then dropped back; the start now counts ticks. A slow braking rise (StepSpeed 6) loses foot support in `StepUpFootPlacementTests`, so every body uses 12.

**Instant step-ups, 2026-11-04.** User: with jump held while running uphill the feet flew away further each frame, and the step-up itself was too fast and unlike common practice. Cause: chained jump step-ups kept `SteppingUp` for hundreds of frames, so the stepper never replanted and stretched the planted leg up to `StepUpLegReach` (2.45 m measured on 2–4 block terraces). Fix (user choice): the simulation now steps like other engines, the move is repeated from the ledge top in the same tick at the same horizontal speed (`StepUpRules.MoveThroughVoxelsSteppingUp`), and `StepUpSmoothing` shows the body catching up over about 0.12 s. Same probe after the fix: at most 1.35 m from the root on the detecting frame. `SteppingUp`, `StepUpDirection`, and `StepSpeed` are gone; `StepHeight` replaced `StepUp`. **[visual]:** walk, run, and jump-hold up stairs; mobs on steps.

<a id="ходьба-боком-в-бою"></a>

## Combat strafing, 2026-11-06

Symptom: in combat mode, walking sideways put both feet far to the side of the body, toes along the travel, stepping together. Cause: the heading catch-up rule from the sharp-turn fix treats any body more than 30° off its travel as turning toward it; a combat body faces the aim, so a strafe kept a permanent 90° catch-up, turning targets and plant yaw by the whole gap. A goblin archer in its 90° bow stance hit the same rule (its `GoblinShotWhileBackingAway` reference was recorded with it and is re-recorded). Fix: catch-up only for a body that turns to its travel ([character-presentation.md](../rules/character-presentation.md#шагатель)). Measured strafe right at 4 m/s (combat mode walks): before 186 planted turned-away frames, 207 frames without support, feet center up to 0.81 m from the body; after 0, 0, 0.51 m (straight walk 0.27 m; the sideways stride is about 1.7 m with the accepted ±0.24 m diagonal split). Test: `HumanoidGaitStandTests.StrafingInCombatMode_KeepsTheFeetUnderTheBodyFacingItsHeading` (fails on the old code).

<a id="ступени-и-стрейф-двуногого-шагателя-2026-11-06"></a>

## Stairs and strafing with the biped cycle, 2026-11-06

Symptoms from the user's check: feet lagged on 1-block stairs; combat strafing crossed and teleported the feet. Stairs, measured on the stand (5 stairs, 2 blocks deep): the separate step-up scene put the lead foot 0.15 m past the edge while the body had moved on, the trailing foot waited for it, and the cycle restarted afterward, so a foot was left up to 1.9 m behind. Footprints on the step top first could not work: a block is twice the hip height and the foot clamp below the hips left the swing hanging at 11.45 between levels; the step top is now a target only once the body is rising to it. Further causes found on the way: a lifting foot aimed from the not-yet-risen shown body landed mid-riser; settling raised a foot left on the lower tread up to the body's ground; a smoothed target height landed a foot 5 cm inside the step top; a stretched-leg rule that preferred the forward foot re-lifted it every swing and starved its partner. After: walking stairs at most 1.07 m behind (running 1.6 m bound). Strafing: across-path separation made a crossover step (1.9 m swing across the body in 0.2 s); now the stance widens by the sideways step and the cycle is limited by reach, so feet never cross (strafe right at 4 m/s: closest gap 0.46 m, about 7.5 steps/s). `CreatureGaitTests` biped sideways cadence at 6 m/s walking stride is now 9.25 steps/s; `LateralRunning_DoesNotDragAPlantedFoot` now sets running intent, as its name says. Run 2026-11-06: 2933/2933 edit-mode tests passed. Biped stepper, stairs, and strafing visually accepted by the user on 2026-11-06.

<a id="двуногий-шагатель-на-общем-цикле-2026-11-06"></a>

## Biped stepper on a shared cycle, 2026-11-06

Symptom: the stepper kept looking unnatural, and every fix (turn path, heading catch-up, retargeting, strafing exception) was another patch on the reactive core. Cause: a foot stepped only after drifting from home, its target was fixed at lift and then clamped against the partner, so sharp turns, strafing, and stops each needed their own rule. Change: Johansen's semi-procedural model for bipeds (rule: [character-presentation.md](../rules/character-presentation.md#шагатель)). First run: running sideways crossed the feet (stance offsets along body right, sideways step longer than the stance width) and separation dragged a planted foot 0.112 m per frame; fixed by separating feet across the path. A fast spin in place left a planted foot 102° behind: the first swing kept a long duration from the slow startup pace while the partner's turn expired; fixed by keeping swings on the current pace and letting a waiting leg keep its turn and re-anchor the cycle. Deleted tests tuned to the old core: turn, strafe, reversal, quarter turn, zigzag, ledge-takeoff stride, stopping recovery. Kept invariants pass; `PlantedFoot_DoesNotMoveAtAll` now checks frames while planted. Pose references re-recorded. Run 2026-11-06: 2935/2935 edit-mode tests passed.

<a id="существа-на-общем-цикле-2026-11-07"></a>

## Creatures on the shared cycle, 2026-11-07

Change: werewolf gaits moved from the queue to `GroundStepper` (rule: [character-presentation.md](../rules/character-presentation.md#шагатель)). Causes found with a frame probe at 1.2–5 m/s: the cycle started only its leader, so a bound partner ran out of reach and the stretched-leg restart drove the gait as a rotary LF→RF→LH→RH sequence; a stretched leg waited for the legs-in-air limit while two others swung and was dragged; restarts set the phase exactly to the leader's, so the cycle never crossed the first leg and the gait never switched. Creature strides use the full usable reach (no `RelativeStepLength`), so from a standstill the second diagonal at home reached the reach limit (r 0.88) one frame before its turn. Fixes: phase mates are queued with the leader; a stretched leg needs only another leg holding the body; a setting-off leg that would run out of reach before its turn steps at once; gait switches lift the old gait's due legs on its beat first. Rejected by measurement: a one-frame reach lookahead for every leg (changed the accepted biped walk start), letting every paw lift at set-off (both biped feet left the ground at a run start), lifting mates in the same frame (broke trot support), forecasting for every leg (re-anchoring broke the bound rhythm: takeoff intervals spread by 16 frames), switching at the nearest group lift (no change), werewolf `StepReachUseShare` 0.7 (slide halved, head entered a step block). Left: a hind paw slides for about three frames at the trot→bound switch near 4.5 m/s ([debts](debts.md)). Pose references re-recorded: only the walk start changed (`WalkOverStepAndStop`, `GoblinWalkAndStop`). Accepted by eye on 2026-11-07.

<a id="диагностика"></a>

## Diagnostics

- Temporary probes measure cadence, planted-foot drift, minimum spacing, and pose hashes. A shift equal to body speed means support is missing. Remove the probe; keep useful regressions.
- Do not save new scripts/tests during the user's network Play session: imports can reload the domain and end it. Record through a temporary `eval_file` in `Temp`; edit source after an agreed Play exit. A repeat on 2026-10-06 kept the trace, but reload caused Entitas/FishNet `OnDestroy` errors. Check normal exit separately using a fresh console cursor.
- Test expectations must account for swing duration and the coordinate frame at planning time, not just `speed/stepLength` or landing axes.
- A normal pattern check must not trigger teleport reset. Landing needs continuous flight.
- Current map: `CharacterProportions.Of` → `HumanRestSizes` / `CreatureRigView`, shared `From` arithmetic; `FootStepper` calculations, `FootPlacement` all-girdle state, `FootMotion` swing/rendering, `PairGroundProbe` girdle support, `BodyMotion` secondary motion, `HumanoidPoseDriver` frame order, `HumanoidPose` inter-frame pose state.
- Edit-mode tests require leaving Play mode. `unity status: ready` with endless `test_status: running` does not prove tests can run; console symptom is `InvalidOperationException: This cannot be used during play mode`. Exit with `editor_stop`; get agreement first during user gameplay. Before `recompile`, call `AssetDatabase.Refresh()` or disk edits may remain unseen and return `up_to_date`. Diagnostics: [unity-editor.md](../pitfalls/unity-editor.md).
