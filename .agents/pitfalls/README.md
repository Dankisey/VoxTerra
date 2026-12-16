<a id="грабли"></a>

# Pitfalls

Read the file for your area before debugging unclear behavior. New entries use **symptom → cause → action/check**; add them to an existing topic.

Use the table below to find the relevant guide.

| File | Scope |
|---|---|
| [unity-editor.md](unity-editor.md) | CLI, eval, dialogs, import, compilation, tests, builds, serialization |
| [packages.md](packages.md) | UPM/NuGet, manifest, packages.config, asmdef |
| [entitas-codegen.md](entitas-codegen.md) | Components, Jenny.properties, Generated |
| [determinism.md](determinism.md) | Generation, order-dependent systems, jobs |
| [voxel-world.md](voxel-world.md) | Memory, pipeline, AO, shaders/shadows |
| [fishnet.md](fishnet.md) | Network, prefabs, bridges, DI, prediction, ownership |
| [third-party.md](third-party.md) | Assets/Plugins and Editor workarounds for library bugs |
| [character-art.md](character-art.md) | Blender/FBX, .vox, armatures, scales/pivots |
| [git.md](git.md) | Line endings and implicit Editor changes |

Link each new guide here and from the relevant rule or [task](../../AGENTS.md#guidance-by-task).

**Verify the result:** success/true means a command was called, not that work finished. Require a changed file, a current build, a report entry, or entity state. The unchanged launcher exe date and no error in a status command do not prove a build.
