<a id="12-принципов-анимации-в-геймдеве"></a>

# 12 animation principles in games

Notes for VoxTerra pose authoring (procedural tracks, no clips; [combat-presentation.md](../rules/combat-presentation.md), [character-presentation.md](../rules/character-presentation.md)). The principles come from Thomas and Johnston, “The Illusion of Life” (1981); the game interpretation comes from the articles below. User decisions override this advice.

The main difference from film: the player controls the camera and action timing. Input or interruption can stop an animation at any moment, and it must read from every angle.

| Principle | Meaning | In games | In VoxTerra |
|---|---|---|---|
| Squash and stretch | Shape changes with impact and speed while keeping volume | Many engines do not scale bones; extended limb poses fake stretch. Strength follows the style; keep it subtle in realistic games | Do not scale parts. Extend hands and feet away from the body; crouch before jumps and on landing. No visible arm or leg connects hands and feet to the body, so rig length is not a limit: stretch beyond the bone for expression or stylization. The troll's hand reaches the goblin wherever it stands |
| Staging | Present an action so it is understood | The player controls the gameplay camera; staging moves into pose silhouette and level design (light, corridors). Full staging is limited to cutscenes | A strike reads from the side and above; the club and blade do not hide behind the body |
| Anticipation | Preparation shows direction, force, and size | Player actions need short windup or input feels sluggish; move preparation into the stance. Enemies use long readable telegraphs for dodging and parrying | Player windups last a few ticks. Long telegraphs belong only to large monsters ([concept.md](concept.md#коммит-и-напряжение)); telegraph through poses, with ground markers for circular strikes |
| Straight ahead and pose to pose | Draw sequentially, or set key poses and in-betweens | Games use pose to pose: states, transitions, and runtime changes. Motion capture is straight ahead, with poses layered on top | A `PoseTrack` has phase keys and arcs between them |
| Follow through and overlapping action | Body parts stop at different times; motion continues after the main action | Follow through must not block input: control returns on its set tick, and the pose tail blends into the next action. Design its interruption separately | Strike hold, release over `StrikeReleaseTicks`, troll belly spring, werewolf tail, bowstring after release |
| Slow in and slow out | Acceleration and braking add weight | Heavy easing during the active phase feels like delay; add weight to follow through, not strike startup | Phase `Ease` and `PoseProgressCurve`; fast strike, weight in recovery and hold |
| Arcs | Living motion follows curves | Straight paths look mechanical; perfectly smooth ones float. A sharp break, such as the head after impact, adds force | Hand, tip, and foot arcs (`Arc`, `TipArc`); check that they do not pass through the body |
| Secondary action | Supporting motion strengthens the main action | Layers over the main animation last longer and must blend with every state. Secondary physics costs frame time | Frame-composer layers: breathing, head sway during interruption, belly, tail. Add layers through the shared `PoseComposer` |
| Timing | Frame count gives weight and character | Game timing controls reaction windows and input feel, not just drama. Practitioner guideline: 50–200 ms response, 0.5–2 s dramatic action | Everything uses 30 Hz ticks: parry windows, windups, and post-strike holds long enough to read |
| Exaggeration | Motion exceeds real life | Needed for readability from the game camera (jump apex hang, enemy knockback). Keep one scale across the project | Cube World/Trove cartoon style: a comic heavy troll and bold poses, with the same scale for all creatures |
| Solid drawing | Shape and volume work from every angle | In 3D, body mechanics: balance, center of mass, support. Poses work from every side | Feet under center of mass, hands outside torso, head over support; model checks (`TrollPresentationTests` and similar) |
| Appeal | The character is clear and interesting | Clear silhouette and character in stance and gait, seen thousands of times. Does not mean cute | Rig gives silhouette and proportions; gait and stance show character, not just rare attacks |

<a id="что-проверять-в-позе"></a>

## Pose checks

- Do not sacrifice player response for cosmetics: a pretty slow pose is worse than an immediate one.
- Enemy telegraphs read before damage from every side and under network latency.
- Action tails stop without a snap on a new strike, interruption, or death.
- Support and center of mass are correct: on one leg, the supporting foot is under the body.
- Arcs do not cross the torso; visuals match hitboxes.
- A side windup turns hips with shoulders, not shoulders alone. For a solid torso, only the hips turn the body.
- A foot raised to add weight does not fight walking: the stepper owns it while moving.
- If it cannot reach, stretch rather than change the intent. A grabbing or holding hand reaches the object exactly, even beyond bone length. A gap is worse than stretch.
- Secondary motion follows support: the jaw opens relative to the placed head; a shoulder item follows the torso. After an action, the shared composer returns moving parts to rest without accumulating rotation across frames.

<a id="источники"></a>

## Sources

- [The 12 principles of animation in video games — Game Developer](https://gamedeveloper.com/production/the-12-principles-of-animation-in-video-games) (Jonathan Cooper, “Game Anim”)
- [The 12 Principles of Animation, Reframed for Games — anim.works](https://anim.works/?p=23056)
- [12 principles for game animation — Game Developer](https://www.gamedeveloper.com/blogs/12-principles-for-game-animation)
- [Applying traditional animation principles to 3D games — Theseus](https://www.theseus.fi/handle/10024/138930)
