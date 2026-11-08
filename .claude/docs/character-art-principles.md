<a id="принципы-арта-персонажей"></a>

# Character art principles

Read before drawing or changing character and creature parts (generators in `Tools/Vox/`), alongside the [character presentation rule](../rules/character-presentation.md). These are design guides drawn from the sources below; user decisions take priority. Animation of the same bodies follows [animation-principles.md](animation-principles.md).

The style follows Cube World and Trove: cartoon voxel characters, bold shapes, a large head, no visible arm or leg segments. Current grid: 1 art voxel = 1/16 block = 0.0625 m; the human head is 10 × 10 × 11 voxels plus ears and nose; faces, eyes, and fine marks use half voxels (`DETAIL_DOUBLE`). Sizes: [human sizes](../rules/character-presentation.md#размеры-человека).

<a id="форма-и-силуэт"></a>

## Shape and silhouette

| Principle | Meaning | In VoxTerra |
|---|---|---|
| Silhouette first | A character must read as a flat black shape | Check each part from the front, three-quarter, side, and back. A race, gender, or option that differs only in color or inner detail does not read at play distance |
| Shape language | Circles read soft and friendly, squares stable and strong, triangles sharp and dangerous; one shape dominates, another supports | Male human: square jaw and shoulders. Female human: tapered lower face, narrower waist. Orc: square and heavy with tusks. Lizardfolk and wolf: triangular snout, crest, ears |
| One signature feature | At low resolution one strong feature beats many small ones | Each race and option has one feature that reads in the thumbnail: tusks, ears, tail, crest, beard, ponytail |
| Detail hierarchy | Large, medium, and small forms, in that order of importance | Big forms (head, hair mass, torso) first; then medium (jaw, ears, hair locks); single voxels and half voxels only for eyes, brows, and accents |
| Exaggerate | Real differences vanish at low resolution | Push differences by whole voxels: a jaw that steps in by one voxel reads, a half-voxel nuance does not |
| Balance | A heavy top needs a counterweight | Large hair or a big beard must not make the head swallow the torso; check the full figure, not only the head |
| Beast bodies stay human-sized | Fur is shown by color and relief, not by mass | A beastfolk torso keeps the accepted human silhouette (at most one voxel more per side): pale throat and belly, a chest bib one voxel out, vertical two-wide fur locks with tapered tips. Wide shoulders, collars, and shoulder-blade mass read as bulky; a ring of different-colored fur with a ragged hem around the hips reads as a skirt; a straight horizontal color line across the collarbones reads as clothing (user 2026-11-08) |
| Paws | Feral paws read by toes, claws, and a lifted heel | Fat toes joined by creases rather than gaps, an arched front, one thin claw per toe, pads only on the underside, the heel lifted so it shows in profile; fur fringes around the ankle read too heavy (user 2026-11-08) |
| Beast hands | Claws read on fingers that can curl | A rigid paw with claws hanging down reads as little legs; the wolf hand keeps the three-phalanx finger rig with 3-wide fingers. Claws grow straight from the fingertip and are flat sideways (base spans the finger thickness, then one column toward the palm); a wide nail plate at the base reads as an arrowhead. Pale palm side with a lobed pad; separate knuckle bumps read as rivets (user 2026-11-08) |
| Tails | A tail reads by its spindle and its tip, not by repeated tufts | Draw it straight, widest past the middle, narrowing to a point; colors follow the angle around the axis so edges run along the tail; the dark tip starts across the tail in a few wide locks of uneven length. Periodic tufts read as a fir tree, tuft shade bands as raccoon rings, an even shaft with a rounded end and a collar as a penis, a dark tip that starts earlier on top as a blot (user 2026-11-08) |

<a id="воксельное-ремесло"></a>

## Voxel craft

- **Convert curves to boxes.** Organic forms become stepped boxy shapes; do not try to imitate smooth curves with noise. Steps should follow the form direction.
- **No floating voxels and no corner-only connections.** Every voxel shares a face with the part it belongs to. An attachment touches the skin or hair it sits on: no air gap between a beard, stubble, or hair and the head.
- **Less is more.** An extra voxel row that does not change the silhouette or the read adds noise. Checker or dot patterns at voxel size read as a net, not as texture.
- **One grid per look.** Mixing voxel sizes ("mixels") is a style choice, not an accident. Today the body uses 1/16 m and fine face marks use half voxels; the troll uses half voxels at double scale so its world grain matches. A new resolution for a whole body part needs the user's decision.
- **Screen size.** A voxel should cover at least 1–2 screen pixels at normal camera distance; smaller detail is lost and only adds noise.
- **Attachments are drawn in place.** Head attachments are drawn in head coordinates and keep the head pivot (`head_attachment`), so they sit exactly where they were drawn.
- **Moving parts follow their bone.** Hair, ponytails, and beards ride on `Head`; parts that should swing need their own bone and motion (as the tail). Long forms behind the head can enter the back when the head turns: keep them close to the skull and short enough.
- **One bone, one rigid voxel part.** The user's Trove-inspired dragon art is the reference for continuous articulated forms: draw each bone's visible section as a separate solid voxel part, then assemble neighboring sections tightly at their joints. Gaps in an exploded authoring view show separate parts, not gaps to retain in the assembled model. Preserve each section's volume and stepped silhouette; bend the chain through bone transforms rather than filling the whole bent form into a slab or stretching its voxels. Place pivots at the joins and check contact in rest and bent poses. For tails, each section carries a bead at its joints: a spheroid symmetric about the bend axis, one voxel inside the cross-section, hidden at rest and keeping the joint round and closed at any bend (`tail_chain_cut.py`); flat section ends show a heel or a gap. This applies to articulated forms such as tails and necks; keep the established floating hands/feet style. Reference images: `Logs/Codex/2026-10-28/user-voxel-art-rigid-parts-1.png` through `-5.png`.

<a id="лицо-и-пол"></a>

## Face and gender

| Feature | Masculine | Feminine | In VoxTerra |
|---|---|---|---|
| Jaw and chin | Square, sharp corners, broad chin | Tapered, soft corners, narrow chin | The lower face must not be one straight line: step the jaw corners and shape the chin by whole voxels |
| Eyes | Narrower, lids closer | Larger, rounder, lash at the outer corner | Eye size and a lash voxel are the strongest face cues on the half-voxel grid |
| Brows | Thick, straight, low; heavier brow ridge | Thinner, higher, arched | Brow thickness and height by half voxels |
| Mouth | Wider | Smaller by a pixel | A small neutral mouth; a stylized smile at this size looks strange |
| Face | Boxy | Softer, rounder | Avoid identical heads with different hair: the head itself carries the difference |

- Iris and pupil front surfaces stay flush with the surrounding eye surface. Replace eye colors in the same voxel layer; do not add a raised iris or pupil layer.
- Low eyes and a high forehead read younger and cuter; eyes in the middle or upper half read older. Keep about one eye width between the eyes.
- Cube World references: female lizardfolk have long lashes and a short jaw; frogfolk change eyes instead of hairstyles.
- Shade under features (brows, nose, lips) only; a fully shaded small face looks heavy.

<a id="волосы-и-бороды"></a>

## Hair and beards

- **Build from masses.** Block hair as 3–5 large directional masses (fringe, side locks, back) before detail; a single shell around the skull reads as dough poured on the head.
- **Clumps and tips.** Neat styles use clumps that curve around the head; messy styles break outward with uneven tips. Upper layers are shorter than lower ones.
- **Check every view.** Hair that looks full from the front can be flat in profile; test front, three-quarter, side, and back.
- **Hairline.** A hairstyle without a fringe still needs a hairline shape at the forehead (side locks, a few short strands); a straight bare band reads as a bald patch.
- **Beards have volume.** A beard wraps the jaw and cheeks with depth on the sides, not a flat plate on the front. Stubble lies directly on the skin and follows the jaw.

<a id="цвет-и-тон"></a>

## Color and value

- **Value first.** A part must read in grayscale. Grouped voxels (skin, hair, eyes, clothing) are tinted by the selected palette ramp: upgraded parts mark ramp steps, older parts use gray steps of the base color ([color groups](../rules/character-presentation.md#общий-путь-существ)).
- **Short ramps.** 3–4 steps per color: shadow, base, highlight, optional deep shadow, with a clear gap between neighbors.
- **Hue shift in palettes.** Shadows lean cool, highlights warm, moderately; full-saturation rainbow ramps look garish.
- **Bold but balanced.** Trove asks for a bold palette whose colors complement each other, blending between a few chosen colors rather than many unrelated ones. Palettes stay small.

<a id="чек-лист"></a>

## Review checklist

1. Render the race sheet: `VoxTerra > Characters > Render Race Sheets` writes `Logs/Codex/<date>/appearance-<Race>.png`; crop the close-ups at full size before judging.
2. Silhouette: does each race, gender, and option read from the front, side, and back at body size?
3. Shape language: which dominant and secondary shapes does this race or gender use?
4. Gender: does the head itself (jaw, eyes, brows) read without hair and clothing?
5. Contact: no floating voxels, no corner-only joins, no gap between an attachment and the head.
6. Noise: no voxel-size checker or dot patterns; detail only where it reads.
7. Hair and beards: masses, clumps, tips, a hairline; volume on the sides.
8. Value: readable in grayscale; ramps short; palette balanced.
9. Report principle → application in the handoff; the look itself is the user's [visual] check.

<a id="источники"></a>

## Sources

- [Trove Art Guide (Trion Worlds, PDF)](http://webcdn.triongames.com/trove/pdf/Trove_Art_Guide.pdf), [Trove style guidelines (Trovesaurus)](https://trovesaurus.com/page=3976/trove-style-guidelines-for-trove-creations), [Trove Wiki style guidelines](https://trove.fandom.com/wiki/Style_guidelines)
- [Cube World Wiki: Frogman](https://cubeworld.fandom.com/wiki/Frogman), [Dwarf](https://cubeworld.fandom.com/wiki/Dwarf), [gamepressure races guide](https://guides.gamepressure.com/cubeworld/guide.asp?ID=21086), [Orcz character creation](http://orcz.com/Cube_World:_Character_Creation)
- [Shape language in character design (Prolific Studio)](https://prolificstudio.co/blog/shape-language-in-character-design/), [3dsense](https://3dsense.net/blogs/shape-language-in-character-design-communicating-through-geometry), [Vsquad](https://vsquad.art/blog/articles/understanding-shape-language-in-character-design/)
- [Masculine vs feminine features (RapidFireArt)](https://rapidfireart.com/2020/02/05/ep-1-drawing-masculine-vs-feminine-features-fix-my-drawing-series/), [Male vs female faces (BingeDrawing)](https://bingedrawing.com/portrait/drawing-male-vs-female-faces/), [Female sprite paint-over (AGS forums)](https://www.adventuregamestudio.co.uk/forums/index.php?msg=377148), [hyperPad: female pixel eyes](https://forum.hyperpad.com/post/8444)
- [Cartoon hair: shapes and volume (Jerwood)](https://jerwoodvisualarts.org/blog/how-to-draw-cartoon-hair/), [Stylized hair clumps (Tripo3D)](https://www.tripo3d.ai/blog/explore/smart-mesh-topology-for-stylized-hair-clumps), [Layered hair (Wikipedia)](https://en.wikipedia.org/wiki/Layered_hair)
- [Voxel characters advice (GameDev.net)](https://gamedev.net/forums/topic/714173-i-need-advice-on-how-to-make-voxel-characters-look-good/), [Mixed voxel sizes (Roblox DevForum)](https://devforum.roblox.com/t/should-voxel-parts-be-consistent/905460)
- [Color theory for pixel art (pixel-editor.com)](https://www.pixel-editor.com/articles/color-theory-for-pixel-art), [Hue shifting (the-pixel.art)](https://the-pixel.art/articles/hue-shifting-pixel-art-shading/), [Fewer colors (art-pia)](https://art-pia.com/guide-color-palette-en.html)
- [Chibi body proportion (Clip Studio)](https://tips.clip-studio.com/fr-fr/articles/4829?org=1)
