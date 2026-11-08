<a id="character-study-workflow"></a>

# Character study workflow (human detail upgrade)

Written 2026-10-31 so a new session can continue. Status and accepted files: the “Detail upgrade” and “Human study part status” notes in [plan-m9.md](plan-m9.md). History of earlier choices: the Codex session logs (see below).

## What is being done

All current races are redone at the new detail level (1/32 m parts, Duel256 colors). Human is done (heads, brows, hairstyles, beards, torsos, hand B, foot C2) and moved into the production catalog on 2026-11-01 (see “Moving a race to production” below). Its accepted sources are in `ArtSource/Characters/Human/`; human sketches and comparison palettes were deleted. First-pass drafts of the other races stay in `Assets/_Project/Art/Parts/Studies/Reference20261028/Duel256/`.

## How the user works

- The user draws or edits in MagicaVoxel and says “updated”. Check the file time (`find ... -mmin`), read the voxel count and bounds, then render. If nothing changed on disk, say so: MagicaVoxel keeps unsaved work only in `Desktop/MagicaVoxel/cache/backup-unsaved.vox`.
- Do not retell what the user changed. Give links, technical facts (voxels, components, colors, size, pivot) and a short opinion; the look is the user's [visual] check.
- For a new piece the user asks for 3–4 sketches first; then edits the chosen one. Hand and foot were drawn symmetric; the right side is the `x -> sizeX-1-x` mirror of the left.
- Sketch files are cropped to the occupied voxels and centered in width, so the model's symmetry axis is the file center and MagicaVoxel mirroring works (user 2026-11-05). Recompute the pivot by the same shift.

## Pipeline

1. Open Unity: `unity open .` blocks, so run it in the background and wait until `unity status` shows `ready`. The editor closes between sessions.
2. Sketches: write each variant with a short one-off script (`Tools/Vox/vox_writer.py`, `character_study_import.read_vox`) into `Assets/_Project/Art/Parts/Studies/Sketches/<Race>/<Piece>/<Variant>/`; print voxel counts and face-connected components. Delete the script and rejected sketches after the choice.
3. Import and render: `unity command eval --timeout 280 "$(cat .claude/tools/character-study/render_sketch_sheet.cs)"`. The template builds the production character on the stand with the Gameplay light, swaps catalog parts (by part name) for sketch meshes per column, imports sketches with a custom pivot (see the pitfall on pivot order), renders the listed views and writes a PNG sheet. Edit `swaps`, `pivots`, and the view arrays per task.
4. Label the sheet with `label_sheet.py` (column labels come from the command line) and read it.
   Other tools in `.claude/tools/character-study/`: `label_columns.py` (one label per column of a sketch sheet), `reference_sheet.py` (labeled contact sheet of reference images), `part_sizes.py` (size, voxels, pieces, symmetry; without arguments it lists every accepted part in `ArtSource/Characters`), `tail_chain_cut.py` (cuts a whole straight tail into bone sections joined by beads). The render template takes a pivot keyed by sketch path when columns differ in size.
5. Result files go to `Logs/Codex/<date>/` (that folder is the project's existing log place).

## Facts worth knowing

- A detail laid on a sloped surface (brows on a forehead) keeps to one row of height and hugs the surface; where the surface steps in depth, fill the step so each side stays one face-connected piece. Climbing rows on a slope spreads the detail over depth layers and tears it (user 2026-11-07). Check the piece count before rendering.
- Hair parts are drawn in the head frame: head cells = hair cells shifted by the pivot difference (formula in the pitfall).
- Colors: Duel256 human ramp roles; underwear (35, 50, 77), underwear edge (24, 31, 47); the ponytail tie uses the edge color; hair one color (136, 80, 65).
- Skin gaps under a new hairstyle are checked by counting head voxels that become open to air compared with the previous hairstyle.
- Accepted sources live in `ArtSource/Characters/<Race>/` (baked Duel256 colors, outside `Assets`). Do not overwrite the user's files; write sketches next to them in the sketch folder.

## Moving a race to production

1. Put the accepted sources into `ArtSource/Characters/<Race>/<Part>.vox` and list the race in `Tools/Vox/character_study_import.py`: part ID, slot, bone, offset, and import pivot per part; the color roles each part may use (group and ramp step per Duel256 color, or baked); the editor rows; and the palettes as ramps whose option 0 is the accepted study look. An unknown color stops the import, so a new shade needs a role first.
2. Run `python Tools/Vox/character_study_import.py <race>` from the project root, then `cd Tools/Vox && python -m unittest test_character_study_import`. It writes `Art/Parts/<Race>/*.vox` and `<Race>Parts.json`.
3. In Unity, run `VoxTerra > Characters > Build <Race> Content` (`RaceContentBuilder`; a new race adds its menu entry next to the human one); it sets importer detail, pivot, and color groups, replaces the race's catalog parts, removes listed old parts, and saves the race.
4. Render with the study template (same light and camera) and compare with the accepted study renders; then run EditMode.

## Earlier history

Codex session logs: `C:/Users/<user>/.codex/sessions/2026/10/28/rollout-2026-10-28T16-58-42-*.jsonl` (the long main session of 2026-10-28 to 2026-10-29). Each line is JSON; user and assistant text is in lines with `type == "response_item"` and `payload.type == "message"`. Extract the text with a short Python script (use `PYTHONIOENCODING=utf-8`). Statements like “зафиксировал как принятое” mark acceptances.
