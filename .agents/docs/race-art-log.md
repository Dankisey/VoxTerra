<a id="журнал-арта-рас"></a>

# Race art log

Accepted art decisions for player races at the 1/32 m detail level. Read it only for race art work, together with [character-study-workflow.md](character-study-workflow.md) (how to sketch, render, and import) and [character-art-principles.md](character-art-principles.md) (art rules and rejected looks). Catalog, color group, and rig contracts: [character-presentation.md](../rules/character-presentation.md#общий-путь-существ). Reasons for race choices: [presentation decisions](../decisions/presentation.md#расы). Accepted sources are in `ArtSource/Characters/<Race>/`; `Tools/Vox/character_study_import.py <race>` and `RaceContentBuilder` build the production race from them. Sketch folders named below were deleted after acceptance unless stated; render and hash files are under `Logs/Codex/<date>/` on the author's machine.

<a id="общее"></a>

## Shared

- Every current race is at the new detail level: 1/32 m voxels, Duel256 colors, one color per pixel role; palette choices are `ColorRamp`s with option 0 among the drawn looks.
- Palette layout (human, orc, wolf): skin 16, hair/eyes/clothing 32 options, in 8-wide rows, each row one family ordered by value or hue; shades come from the same Duel256 row. Eyes use the shared `EYE_RAMPS` for every race, so the default eye is option 0 (red).
- Accent colors are the neighboring darker entry of the selected ramp, never a multiplied color.
- Every race except the human wears its own loincloth instead of underwear, in the clothing color group. Races with a tail (wolf, lizardfolk) get no loincloth: a back flap would hang where the tail grows; their hips stay fur or scales.
- Hands: every player race uses the three-phalanx finger hand (palm plus 11 phalanx pieces). Goblins and the troll keep cube hands. A race may declare its own hand with claws (wolf); claws stay in on a hand that holds an item.
- Tails are drawn straight and bend only through `Tail`/`TailMiddle`/`TailTip`: `.agents/tools/character-study/tail_chain_cut.py` cuts the whole file at "9,19" voxels from the root; re-cut after every edit of the whole file. Tails rest in the shared player S pose.
- Hairstyles are rigid on `Head`; swing is a debt.
- No fifth race for now: frogfolk or a replacement is not started until the user brings it up ([debts](debts.md)).

<a id="человек"></a>

## Human

- Sources: `ArtSource/Characters/Human/`. Hands/feet are IDs 99–102, brows 97–98.
- Head: one shape for both genders, beveled corners on broad flat planes, small round nose, eyes drawn on the head (one face per gender). Brows are separate permanent parts touching the forehead (four upper cells plus the outer tip), colored by a darker hair step. The male has no lashes and one row less of eye art than the female. Blush is removed; redraw it at 1/32 m if wanted.
- Torso: skin with underwear in the clothing group (base plus darker edge); the clothing color also drives the flip-flop straps and the ponytail tie.
- Hand: user hand, variant B RoundedBottom (lower palm corners cut). Foot: C2 flip-flop with straps in the underwear color and a tall ankle block (user choice), one shape for both genders.
- Hairstyles: Short (the user's edit), Bob, Ponytail (Short cap with the old tail and tie), Long (hem lifted, smooth V hem), Bun, Messy (rebuilt on the Short base); all six ship. Beards: Stubble (half-voxel skin-contact layer, joined moustache) and Full; every cheek or jaw patch connects by faces through the head.
- Hair shade: one shade beside the base, drawn as continuous one-voxel-wide bands along lower edges and lines that separate forms; no scattered dots, no light accent, the fringe over the face stays plain; a band on a stepped hem shares faces between steps. Shade share grows with hair volume. Each lock ends in a rounded lobe cut apart at the grooves, filled by a 3–5 voxel band whose top edge rises one voxel at every separator. Draft generator: `.agents/tools/character-study/make_hair_accents.py`.

<a id="орк"></a>

## Orc

- Sources: `ArtSource/Characters/Orc/` (13 files). Parts 37/38/42/43/47/48/50–52, brows 103/104, boots 105/106; hands are the human finger hands 99/100.
- Heads carry their ears and eyes. Male: sketch D heavy jaw; the thin ear tips touch the ear only by edges and corners (user choice). Female: narrower lower face, softer jaw corners, a lash at the outer lid corner. Brows (male, female thin slanting B4) and tusks are separate parts. Tusks: Small, Large, Broken (left Large, right a one-voxel stump); the feature row title is Tusks for both genders. Bald is an empty hairstyle.
- Hairstyles: Topknot V2 (shaved sides, top band to a knot at the back) and Mohawk V4 (flat crest of three locks narrowing to 2 voxels, 2-row shade band at the base).
- Torsos: the human silhouettes widened, with a terraced male belly and a soft female belly. Loincloth: short rigid front and back flaps under the torso, part of the torso mesh, belt with a bone toggle; hide in the clothing group, belt, toggle, and the sand fur hem baked. Female top is a hide band with a three-wide strap from the left shoulder at an even 45° step, no strap on the back.
- Clothing palette: 8 hide shades (`ORC_HIDE_RAMPS`); boot wraps and the topknot tie follow the hide.
- Feet: open-toe leather boot M1 with three clawed toes (claws in the tusk color), a fur cuff in the hair group, and a strap in the clothing group (references: WoW Grunt's Ankle Wraps).
- Baked: eye white, pupil, lid, mouth, tusks, claws, boot leather, boot fur.

<a id="зверолюд-волк"></a>

## Beastfolk (wolf)

- Sources: `ArtSource/Characters/Beastfolk/`; parts in `Art/Parts/Beastfolk`; shown as Beastfolk, files keep the Wolf prefix. Classic parts 109–119, Dark Crown 120–129, Pale Cheeks 130–139, hands 107/108.
- Heads: male M3 (medium muzzle, dark lip line, one fang per side, brow ridge, cheek wedges, upright ears with pink inner, nape tufts); the lowest cheek wedge is removed so the head bottom meets the torso top. Two single nape voxels are kept on purpose. Female: no fangs, shorter and narrower muzzle; lash = the lid extended one voxel past the outer eye corner and one voxel down, never up (user rule). Brows are painted into the head (thin, dark, one row), in a darker fur step, and markings treat them as fur.
- Manes: Smooth (empty), Crest (with the nape mass), Side Sweep (asymmetric on purpose), Tousled; one mane serves both genders.
- Torsos: the human silhouettes, no wider; pale throat-to-belly patch with a toothed edge, pale inner-thigh wedge, fur locks over the hips. Female has no top: one pale shape over the bust whose sides step down in two-row tufts, never a straight color line over the collarbones (user rule). No clothing color: `HasClothing` false.
- Paws: three fat toes joined by creases, one thin dark claw per toe, pads only underneath, heel lifted on a curve; width 9, import pivot x 4.5.
- Hands: own clawed finger hands (3-wide fingers, palm 2 voxels wider, three fingers and a thumb, pads), claws per finger on the distal bone; the thumb turns further out (`ThumbTurn`). Claws grow on any visible action and shrink at rest; a feral holds no weapons, so grip shapes are not checked on the wolf.
- Tails: Long (`Flame` files: straight spindle, pale underside, darker dorsal band, dark tip in five uneven locks) as one part with pieces, and Short on `Tail` alone. The Short tail may sit up to 43 mm into the ground while seated (accepted).
- Markings are a row of ready files, not masks: Classic, Dark Crown (husky cap and wolf saddle), Pale Cheeks (husky mask). Only parts that differ from Classic are stored, with the marking suffix, same voxel counts, sizes, and pivots; `CharacterRaceOption.PartSwaps` applies them.
- Palettes: fur 16 (rows Drawn…Black / Cream…Dark Brown), mane 32 (gray, blue, warm, red, fantasy). Pale fur is derived from the chosen fur in the shader (`SkinLight` steps 1–2). Pads, nose, claws, and pink inner ear stay baked. The race-sheet stand light is too dim to judge palettes: use Gameplay light.

<a id="ящеролюд"></a>

## Lizardfolk

- Sources: `ArtSource/Characters/Lizardfolk/`; parts in `Art/Parts/Lizardfolk/` (`LizardfolkParts.json`); race id 4. IDs: horns 84/85, frills 86/87, torsos 90/91, hands 95/96, heads 140/141, Two fins 142/143, Tall fins 144/145, feet 146/147, tail 148.
- Lore and classes: [concept](concept.md#класс-оружие-и-активные-способности). Cultural detail sits in the torso mesh.
- Heads: eyes on the heads, no brows, no face row. Male: longer snout, slanted eyes, nose disc with two nostril dots, a row of teeth under the overhang; the mouth gap between the front teeth is dark. Female: built from the male, no top crown terrace, almond eyes with a slit pupil, a lash flicking out and up, narrower lower jaw and snout tip.
- Extras (one row, no None): Horns (upper pair swept back from behind the eye, a slim lower spur; female one step slimmer), Frill (triceratops shield wrapping to the cheeks, light face with dark ribs, seven gold bumps per side), Two fins and Tall fins (webbed fans behind the eyes). Frill/fin width up to 30 is an accepted art exception; collision shapes stay shared.
- Torsos: fiber sash over one shoulder with a jade plaque in a gold frame (male), red chest band with the plaque on the back hip (female); pale belly and throat; scaled hips, no loincloth. Not mirror-symmetric.
- Feet: one shape for both genders, lifted heel, three heavy toes with hooked dark claws; width 11 accepted for the toe splay.
- Tail: one tail for both genders, sawtooth dorsal ridge fading by the last joint, pale underside wedge, no dark tip; widths 9/7/5/3 so the crest stays centered.
- Scale coloring: one coloring only, countershading over the drawn shading, a one-voxel light band at the pale belly, throat, and tail underside. Hands are the human finger hand recolored (scales on the back, pale palm), no claws.
- Color roles: scales Skin steps 0/1/2; light band and frill face/fin membrane SkinLight step 0; eyes Eyes; red band and edge Clothing steps 0/1; baked pale, pupil/mouth, dark tips/claws/lash, teeth, gold, beige fiber, jade. Palettes: scales = the earlier 32 lizard colors as ramp bases, clothing = 8 dyed fiber ramps (`LIZARD_FIBER_RAMPS`), hair row hidden (`HasHair` false).
