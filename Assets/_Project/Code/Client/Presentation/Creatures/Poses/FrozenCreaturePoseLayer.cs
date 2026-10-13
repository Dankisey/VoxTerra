using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Цели замороженного тела для снятия живых добавок при смерти.</summary>
    public sealed class FrozenCreaturePoseLayer : IPoseLayer
    {
        private readonly Dictionary<CreatureBone, BoneTarget> _targets = new Dictionary<CreatureBone, BoneTarget>();

        public PoseLayerKind Kind => PoseLayerKind.BodyMotion;

        public void Clear()
        {
            _targets.Clear();
        }

        public void Set(CreatureBone bone, in BoneTarget target)
        {
            _targets[bone] = target;
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            return _targets.TryGetValue(bone, out target);
        }
    }
}
