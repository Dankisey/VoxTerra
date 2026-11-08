---
name: voxel-character-art
description: Sketching or redoing a voxel character or creature part for VoxTerra (head, brows, hair or mane, torso, hands, feet or paws, tail, ears, tusks, gear on the body) at the 1/32 m detail level, including race detail upgrades. Use when the user asks for sketches, variants, or a redo of a .vox part. Invoking this skill is the user's standing consent to web search and to downloading reference images.
---

# Voxel character art

The user should not have to say "take your time", "find references", or "compare with what we have". This skill is that request. Do all of it on every part.

Consent: using this skill allows web search and downloading reference images without asking again. Downloads go to the scratchpad, never into the project.

## 1. Read first

- [character-art-principles.md](../../docs/character-art-principles.md): style, silhouette, voxel craft, color, and the review checklist. Report principle → application in the handoff.
- [character-study-workflow.md](../../docs/character-study-workflow.md): pipeline, render template, how the user edits, moving a race to production.
- The race's "detail upgrade" notes in [plan-m9.md](../../docs/plan-m9.md): accepted parts, user decisions, rejected directions, pivots, colors. Do not reopen what is recorded there.
- [character-presentation.md](../../rules/character-presentation.md) for slots and bones, and [pitfalls/character-art.md](../../pitfalls/character-art.md) (pivot axis order).
- Recalled memories about the style (Cube World / Trove; floating limbs with no leg or arm meshes; 1 voxel = 1/32 m; hair shading; gender details).

## 2. Compare with the new-detail models, not the old ones

Only some models are at the new level. The accepted 1/32 m parts are the files in `ArtSource/Characters/<Race>/` (baked Duel256 colors), and the races listed in `Tools/Vox/character_study_import.py` are the ones already in game from them. List them at the start:

    python .claude/tools/character-study/part_sizes.py

Everything else in `Assets/_Project/Art/Parts/` (races not yet moved, the werewolf, winged, goblin, and troll parts, the shared `HandLeft`/`FootLeft`) is old: drawn at 1/16 m or upscaled from it with flat ramps. Use old parts only for rig fit and the part's slot, never as the style or detail target. An `_detail: 2` import setting does not prove a part is new.

For the part being drawn:
- Take the matching accepted part of another race (torso → human and orc torsos, feet → human and orc feet) as the size and proportion baseline. Print its size, voxel count, and profile rows; state how far the sketch departs and why.
- A beast race is not bigger than the baseline unless the user asks. Width and depth grow by at most a voxel per side for fur; mass goes into color and one-voxel relief.
- Render the sketch on the stand with the race's accepted parts swapped in (head, torso, paws), so it is judged on the real body, and put the current or previous accepted look in one column for comparison.

## 3. References

- Ask once which games or images the user has in mind, unless the plan notes already name them. Then search widely: stylized and non-voxel art counts, and mods often show the exact feature (FFXIV feral paws came from mod pages).
- Getting images: Sketchfab API `https://api.sketchfab.com/v3/search?type=models&q=<query>&sort_by=-likeCount` returns thumbnails; Heliosphere mod pages carry `heliosphere.app/api/web/package/.../image/<n>` links; Wikipedia and SmashWiki images load through their `api.php?action=query&prop=imageinfo&iiprop=url` (Wikipedia uses `/w/api.php`). Fandom and Nexus images are blocked for scripts. Keep each download set in its own scratch folder.
- Build a sheet and read it: `python .claude/tools/character-study/reference_sheet.py Logs/Codex/<date>/<Part>Refs.png "Label=path" ...`. Open the best two or three at full size.
- Write down the concrete features the references share (proportions, how toes or locks are separated, where color changes, what hangs or sticks out) and which ones fit the Cube World / Trove style. Sketches must answer to that list, not to a memory of the game.

## 4. Iterate before showing

- Write each round with a one-off generator script in the scratchpad (`Tools/Vox/vox_writer.py`, `character_study_import.read_vox`); a height-map or per-column builder with parameters makes later rounds cheap.
- Check every file: pieces = 1 (face-connected), mirror symmetry, size, pivot (x, up, depth) recomputed after cropping, no detail that lies only on edges or corners. Crop and center in width so MagicaVoxel mirroring works.
- Render: copy `.claude/tools/character-study/render_sketch_sheet.cs` per task. A pivot keyed by the sketch path overrides the part-name pivot, so columns of different sizes render in one sheet. Use views that show the feature: close front three-quarter, side profile far enough to see the whole outline, top, underside, back, whole body. Label with `label_columns.py`.
- Critique each round against the reference list and the review checklist, write the faults down, fix, and render again. Run 3 to 6 rounds yourself. Throw away rounds that only differ in noise.
- If the editor closed, start it (`unity open .` in the background) and wait for `unity status` to show `ready`; `success: true` alone does not prove the sheet was written, so read the PNG.

## 5. Show the user

- Show 2 to 4 of the best variants plus the previous or accepted look for comparison, as a clickable link to the labeled sheet.
- For each: one line on what it is, voxel count, size. Then what changed since the last round and why, tied to the references. Then your own honest faults with each and a recommendation.
- When the user edits a file and says it is done: find it by time, report technical facts (voxels, size, pieces, symmetry, colors, pivot) and a short opinion, without retelling their edit. Mirror the right side from their left when the part is paired.

## 6. On acceptance

- Copy the accepted file to `ArtSource/Characters/<Race>/<Race><Part>.vox` (paired parts: left and its mirror).
- Record it in the race notes of plan-m9 in both `.claude/docs` and `.codex/docs`: the look in a few words, the source sketch path, file, voxel count, size, pivot, colors, and any rejected direction with the user's reason.
- Lasting lessons about style go into [character-art-principles.md](../../docs/character-art-principles.md) and its Codex mirror, not into this skill.

## Style lessons

Lessons from accepted parts (beast bodies, paws) live in the shape table of [character-art-principles.md](../../docs/character-art-principles.md#форма-и-силуэт). A part centered on an odd width has a half-voxel pivot (for example 4.5); the race builder reads float pivots.
