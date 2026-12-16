---
paths: ["Tools/Blender/**", "**/Art/**", "**/*Rig*.cs", "**/*Vox*.cs", "**/*Character*.cs"]
---

<a id="арт-персонажа-fbx-и-vox"></a>

# Character art, FBX, and .vox

<a id="тетива-медленно-возвращается-вместе-с-кистью-после-выстрела"></a>

## Bowstring slowly returns with the hand after a shot

At Release, the hand gestures backward; Recovery returns it forward. If `BowLayer.FitStringToHand` follows the hand in every phase, the string draws farther after release and then slowly straightens. Keeping the Nock mask at Release also leaves the arrow on the bow after gameplay emission.

Follow the hand only during Draw/Hold. Express the release point in bow-local axes; return independently on the phase clock. Show Nock only during Draw/Hold. Check actual segments on player and goblin: `BowStringReleaseTests`. Timing: [decision](../decisions/presentation.md#выпуск-тетивы).

<a id="таз-крутится-волчком-в-боковом-ударе"></a>

## Hips spin during a side strike

2026-10-19: katana strikes and knife throws spun the body. `TrackTorsoPlacer` set the hips target as `twist × hips.rotation`, but `PoseComposer` collects layer targets before resetting bones to rest. `hips.rotation` held the previous frame's result, including its twist, which accumulated each frame (179° instead of 27°). Pose baselines missed this because they captured the bug unchanged.

A layer that rotates a bone over the pose below it returns an additive turn (`BoneTarget.AddTurn`), not a target based on the bone's current rotation. Check: `StrikeHipsTurnTests` (hips stay within the track over the whole combo and return to zero afterward).

<a id="пустая-кисть-вращается-по-скрытому-клинку"></a>

## Empty hand follows a hidden blade

The pose sets WeaponRotation even for a body ability. Check **whether a weapon is currently in the hand**, not the general armed state. IsHoldingWeapon means drawn and not sheathed. An empty hand follows the torso. An ability draws the katana only through its DrawsFromSheath. In a combo, the missing flag means the katana is already drawn.

<a id="кости-lossyscale100"></a>

## Bone lossyScale=100

FBX_SCALE_NONE puts meter/centimeter conversion in local transforms; the child mesh grows 100 times. Export with FBX_SCALE_ALL for unit root/bone scale.

Keep procedural rig bones disconnected (`use_connect = False`) so effectors can move independently. Export with `add_leaf_bones = False` to avoid synthetic end children.

<a id="bake-axis-conversion-зеркалит"></a>

## Bake Axis Conversion mirrors the rig

This repeats the exporter's conversion; LeftHand ends up at +X. Do not enable it. **The old advice to keep −90° on the FBX is replaced:** build_character_rig.py converts the table to Unity axes and rotates the armature +90° X, canceling export −90°. X is not flipped. Clear the old −90° in the prefab, then reserialize NetworkObject. The Rig wrapper remains the view/prediction graphics.

<a id="подъём-таза-ввёл-торс-в-голову"></a>

## Raising the pelvis pushes the torso into the head

The torso bottom is at Hips; the mesh has a fixed height to the head. When changing PELVIS, change the human torso .vox heights and check knee height separately. 2026-08-30: pelvis +2 art voxels, torso 14→12 layers. Rest scale 1 does not reveal the error.

<a id="vox-лежитзеркален"></a>

## .vox lies sideways or is mirrored

File up axis is Z; Unity uses Y. Swapping Y/Z changes handedness without another reflection. Use one conversion: VoxMeshBuilder.ToUnityAxes and its inverse. Check with AxisProbe.vox, which has colored rays of different lengths.

`VoxParser` reads direct MAIN children and takes the first model and palette. Missing RGBA gives white colors for tinting. File sizes and voxel coordinates remain in file axes until mesh construction; keep file-derived size arithmetic wide before bounds checks. Increment `VoxImporter.IMPORTER_VERSION` when parsing or mesh output changes to invalidate imported meshes.

<a id="палитра-сдвинута-на-один"></a>

## Palette is shifted by one

XYZI numbers colors from 1; RGBA entries from 0. Entry i is color i+1. VoxParser already handles this. Regression: Parse_TakesColorFromIndexShiftedByOne. Do not change the test to match a wrong color.

<a id="часть-висит-на-полвокселя"></a>

## Part floats by half a voxel

Bone height is not a multiple of 0.0625 m (art voxel 1/16). Example: ankle 0.12 with foot 0.125 put it 5 mm below ground. Armature heights must align to the grid. Change proportions in the armature, not by scaling/offsetting parts around a wrong pivot.

**The old shape==HEIGHT recommendation is canceled:** model 2.0, shape 1.9375, Rig scale=shapeHeight/SHAPE_HEIGHT, normally 1. CharacterCatalogAssetTests enforces the relationship.

<a id="редакторский-пробник-перекручен-игра-правильная"></a>

## Editor probe is twisted, but the game is correct

PrefabUtility.InstantiatePrefab does not call Awake; CreatureRigView has not captured rest rotations, and HumanRestSizes.TorsoLength=0. Before assembling the probe, call CaptureRestPose through reflection. Awake does this at runtime; no second call is needed.

<a id="custom-pivot-в-неверных-осях"></a>

## Custom pivot uses the wrong axes

_customPivotVoxels in .vox.meta uses **Unity axes and voxels of that model**. Long file Z becomes metadata Y: (width, along the model, depth). Recalculate the value when detail changes.

Old katana check with a grip pivot: bounds Y −0.375..+1.469, X/Z centered. Authored dimensions may change; this is a diagnostic example, not a current universal test.

<a id="модель-выросла-pivot-прежний"></a>

## Model grew but the pivot stayed unchanged

A custom pivot is not derived from size: 36→48 voxels requires center 18→24. Changes to build_weapon_models.py must include .meta for all skins, ForceUpdate, and a bounds.center check on a symmetric model.

<a id="светлая-прожилка-внутри-тени-головы"></a>

## Bright seam inside the head shadow

The seam remained on a stationary character. A `.vox` mesh has separate flat faces with different normals. URP normal bias offsets them in world meters along those normals, opening the shadow at seams. With an art voxel of 1/16 m, or 1/32 m at detail 2, this offset is large relative to small details.

The `ShadowCaster` pass in `CharacterVertexColor.shader` uses only depth bias: `positionWS + _LightDirection * _ShadowBias.x`. This remains to prevent self-shadowing. Normal bias is disabled only in this shader; world settings stay unchanged.

Check: original/fixed/original from one view must restore/remove the seam inside the head shadow. Then check shadow continuity and no shadow acne on head, body, and weapons while rotating camera and character. A different cause of a distant strip: [cascade fallback](voxel-world.md).

Saving screenshots: [unity-editor.md](unity-editor.md).

<a id="меш-пересобран-редактор-рисует-прежний"></a>

## Mesh was rebuilt, but the Editor draws the old one

2026-10-07: GoblinContentBuilder copied a new mesh into the existing asset with CopySerialized to preserve its GUID. Vertices, bounds, and disk file were new, but preview and Play in the same session drew the old shape with new triangles: the GPU copy did not update. ForceUpdate import of .asset did not help.

Fix: after SaveAssetIfDirty, call Resources.UnloadAsset(mesh), then return a freshly loaded AssetDatabase.LoadAssetAtPath. Check a preview from the fresh file (the image reader may cache a PNG with the same name). Builds read disk and do not have this bug.

<a id="история-humanoid--заменено-m6"></a>

## Humanoid history — replaced in M6

**Do not use as the current workflow.** Avatar, Animator, and clips were removed. animationType=None; bones come from CreatureRigDefinition. Rig_ImportsWithoutAnAvatar prevents reintroducing Humanoid.

| Symptom | Cause / old check |
|---|---|
| A valid Avatar collapsed head-to-foot distance from 0.946→0.012 m | Stale human/skeleton metadata in .meta; ImportAsset did not rebuild it. HumanPose Get→Set exposed broken identity; clearing metadata restored it |
| Retarget laid the body on its side | Animator ignored root −90°. Testing the clip on its own armature separated clip and rig issues; axis fix is above |
| A manually named clip sank by 0.64 m | New ModelImporterClipAnimation had keepOriginalPositionY/XZ/Orientation=false; center of mass shifted the root. Explicit true values fixed it |

A disabled Animator did not reset the last pose, so rest was measured on a fresh instance. Comparing models at one path could read cached data; independent variants need separate paths. WeaponSocket did not cause the collapse; a new file simply got fresh metadata.

A probe on 2026-08-29 showed +90° rotation survives Blender clip baking. The clip ban was accepted later. This fact does not justify restoring the removed system.

<a id="стрела-висит-у-края-модели"></a>

## Arrow floats at the model edge

2026-10-08: a stuck arrow tip sometimes floated a few centimeters off the model, near edges. Two causes: the BodyHitbox zone box is the model's rest-pose bounds, not its shape. Box placement left 32% of wolf torso tips outside the mesh (back behind the withers below the box, up to 19 cm); goblin and bat heads had fractions of a percent (cut edges, roundness). On a humanoid, the arrow followed Chest, but the one-piece torso sits between Hips and UpperChest and turns half as much; torso rotation moved edge tips outside the model.

Fix: choose the location by the box, then seat the tip in visible zone-part triangles in the current pose (BodyRestFitter). Anchor the arrow by its tip in the axes of the part it entered. Do not compensate with box size, inset, or depth: the box does not know model shape or pose. Check: ProjectileBodyRestTests.

<a id="кисть-на-тик-улетает-после-удара-увеличенного-существа"></a>

## Hand flies away for a tick after an enlarged creature strikes

2026-10-17, troll: on the first tick after a strike, the fist and club jumped twice as far as the guard position. On pose release, equipment requests the stowed grip (`WeaponAssembly.TryGetGuard` with `preferStowed`), but `TryGetStowedGrip` returned a weapon position in view meters. `BodyMotionLayer` passes guard through `PoseFrame.PosePoint`, which multiplies by armature scale again. Player scale is 1; the goblin bow has no two-handed segment, so neither showed it.

Fix: divide the grip point by `CreatureRigView.ArmatureScale` (guard uses normal height), and use a stowed grip only for weapons stowed in guard (`IsStowedInGuard`). Check `TrollPresentationTests` and measure the hand on the test stand by ticks after a strike.

<a id="пустой-угол-габарита-наклонённого-торса-уходит-под-землю"></a>

## Empty bounds corner of a tilted torso goes below ground

`Renderer.bounds.min.y` may report false penetration: the wrap's bottom edge covers only part of the mesh depth, while the rotated AABB includes an empty lower corner. A roar check with a 45° lean gave −0.09647 m by bounds but +0.03523 m by actual vertices. For precise ground checks, measure world-space vertices of `MeshFilter.sharedMesh` with the same tolerance. Do not raise the pose for an empty corner. Check: `TrollPresentationTests`.

<a id="зеркальные-глаза-и-клыки"></a>

## Eyes and tusks lean the same way

2026-10-26, orc parts: both tusk tips narrowed toward the same X side. The right eye iris was shifted one half voxel, making Stern uneven. Both sides had independent coordinate arithmetic. Draw one eye with its colors/lash, then reflect the whole drawing around the head center; use the same reflection for intact tusks. Keep unequal lengths only for Broken. The orc generator and its test were removed with the orc detail upgrade; the reflection rule still applies to new drafts. A mirrored pair can still look cross-eyed: check pupil centering separately (user correction, 2026-10-27).

<a id="нижняя-челюсть-вместо-всей-морды"></a>

## Lower jaw versus the whole mouth area

2026-10-27, orc: extending every authored jaw row also pushed the area above the mouth. The user marked the lower-lip/chin region. Limit the forward depth to that height band; restore the upper band separately. Move the mouth and tusk pivots with the lower edge, and compare the profile. `test_forward_projection_is_limited_to_the_lower_jaw` checks both the extended lower band and the restored upper band for both genders.

<a id="пивот-vox-порядок-осей"></a>

## Study part pivot order is x, up, depth

2026-10-31, human hair study: hair files sketched in the head frame landed in the wrong place (a hairstyle sank over the eyes). The `_customPivotVoxels` of a `.vox` study part is written as (x, up, depth), while the file cells are (x, depth, up): the second pivot number is the file Z (up) and the third is the file Y (depth). Fix: when moving a part into another frame, shift the file cells by (sx, sy, sz) and write the pivot as (px + sx, up + sz, depth + sy). The head frame is the head file itself; a part with pivot (px, up, depth) maps to head cells by `head = hair + (12 - px, 11 - depth, 0 - up)` for the head pivot (12, 0, 11). Check: render the part on the head; a transposed pivot shows as a vertical or depth offset.

<a id="magicavoxel-пустой-воксель-ширины"></a>

## Extra empty voxel of width shifts the cells

2026-10-31, human Bob shading: the file had one extra empty voxel of width, and the mirror tool in MagicaVoxel worked about the wrong center. The user removed it, which moved every cell by -1 in x (bounds 1..28 became 0..27, mirror sum 29 became 27). Any change of the workspace bounds changes the cell coordinates, so the import pivot must change with it (Bob: pivot x 15 to 14). After each user save, compare the bounds and the mirror-symmetry sum (x + x' of paired cells) with the earlier file.

<a id="рендер-эскизов-переписывает-импорт"></a>

## Sketch render rewrites the importer of swapped files

2026-11-10, lizard female head: a column swapped in the production `Lizard/FemaleHorns.vox`, and its `.meta` lost `_hasColorGroups: 1`. Cause: `render_sketch_sheet.cs` applies a custom pivot and turns off color groups on every swapped file. Fix: swap only copies under `Studies/`; the template now throws on other paths. Restore a touched production `.meta` with git.
