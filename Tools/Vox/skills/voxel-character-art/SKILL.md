---
name: voxel-character-art
description: Create, revise, and review VoxTerra character and creature .vox parts at 1/32 m, including race upgrades, torsos, heads, hair, paws, tails, horns, and worn details. Use for sketches, comparisons, edits, and acceptance of VoxTerra voxel parts, including follow-ups such as more lizardfolk torso variants or checking a MagicaVoxel edit.
---

# Voxel character art

## Establish the baseline

- Work from the VoxTerra repository root. Read `AGENTS.md`, `.codex/docs/debts.md`, `.codex/docs/character-art-principles.md`, `.codex/docs/character-study-workflow.md`, the relevant milestone plan (currently `.codex/docs/plan-m9.md`), `.codex/rules/character-presentation.md`, and `.codex/pitfalls/character-art.md`. Carry forward accepted parts, pivots, palette roles, references, and rejected directions. Check Git status and preserve the user's MagicaVoxel edits.
- Run `python .codex/tools/character-study/part_sizes.py` to inventory the accepted source art under `ArtSource/Characters/`. Check `Tools/Vox/character_study_import.py` to see which races use the new sources in game. Use older parts for slot and rig fit. An importer detail of 2 alone does not establish that the art was authored at 1/32 m.
- Choose matching accepted 1/32 m parts as the proportion baseline. Compare dimensions, voxel counts, and relevant profile rows. Follow the project's shape guidance for human-scale beast bodies, relief, and floating limbs. Explain deliberate departures.
- Recover the latest study files and renders before starting another round. Reuse recorded choices and follow the project workflow for unresolved design choices and approval.

## Gather references

- Reuse the games, styles, and images already agreed in the plan. If the visual direction depends on a reference that is still unspecified, ask which game, mechanic, or image to use. Follow the project's web-search permission rule. Keep downloads in scratch.
- Include stylized non-voxel art where it clarifies a shape or material. Build a labeled contact sheet with `.codex/tools/character-study/reference_sheet.py` and inspect the strongest references at full size. Extract specific traits such as outline, layer transitions, attachment placement, and color breaks. Translate them into the project's Cube World / Trove style.

## Sketch, measure, and render

- Keep one-off generators in scratch. Reuse `Tools/Vox/vox_writer.py` and `character_study_import.read_vox`. Write new variants under `Assets/_Project/Art/Parts/Studies/Sketches/<Race>/<Part>/<Variant>/`. A layer or column profile is useful for comparing silhouette variants.
- Crop to occupied bounds and center the symmetry axis for MagicaVoxel. Inspect dimensions, voxel count, color use, face-connected components, and expected symmetry. Document intentional asymmetry or separate components and check contact with their host mesh. Recompute the pivot after any crop or translation. File cells are (x, depth, up); the Unity import pivot is (x, up, depth). Preserve half-voxel pivots when required.
- Use a scratch copy of `.codex/tools/character-study/render_sketch_sheet.cs` with sketch-path pivot overrides. Swap only copies under `Studies/`; the template rewrites importer settings. Use the installed Unity CLI workflow and wait for the editor to be ready. Open the actual PNG to confirm the render.
- Render on the stand under the Gameplay light with the race's accepted parts in context. Include the current or accepted look and views that expose the feature, including profile and whole body where fit or silhouette matter. Label the comparison with `label_columns.py` or `label_sheet.py`. Save render output under `Logs/Codex/<date>/`.
- For new designs, critique and refine several rounds before presenting, typically three to six. Judge at both close and whole-body scale. Keep the strongest distinct variants.

## Review and acceptance

- Show two to four useful variants alongside the baseline, within the count agreed for the task. In ChatGPT Work, save the verified comparison PNG as a user-facing file with the supported file workflow. Include a clickable link to the saved file. If the workspace image path has failed in chat, use the saved ChatGPT file link. Confirm the save succeeded and the link identifies the same PNG before handing it off.
- Report dimensions, voxel counts, tradeoffs, and a recommendation. Tie visible changes to the reference traits and project art principles. Distinguish measured checks from the user's visual acceptance.
- When the user saves an edit, locate the changed file by path and modification time. Inspect its bounds, colors, components, symmetry, and pivot before rendering. Preserve the exact edit and derive paired right-side parts from the accepted left when appropriate.
- After explicit acceptance, copy the selected source to `ArtSource/Characters/<Race>/<Race><Part>.vox` as agreed. Record the sketch path, final source, geometry, pivot, colors, and consequential rejected directions in both milestone-plan mirrors. Record reusable art lessons in both character-art-principles mirrors. Use the production import and RaceContentBuilder only at the agreed integration step, with the workflow's catalog and render checks.
