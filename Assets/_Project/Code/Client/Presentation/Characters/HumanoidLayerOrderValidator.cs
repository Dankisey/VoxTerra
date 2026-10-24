using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    public sealed class HumanoidLayerOrderValidator
    {
        private readonly GenericPoseLayerOrder _genericPoseLayerOrder;
        private readonly HumanoidLayerOrderFactory _humanoidLayerOrderFactory;
        public HumanoidLayerOrderValidator(
            GenericPoseLayerOrder genericPoseLayerOrderDependency,
            HumanoidLayerOrderFactory humanoidLayerOrderFactoryDependency
        )
        {
            _genericPoseLayerOrder = genericPoseLayerOrderDependency;
            _humanoidLayerOrderFactory = humanoidLayerOrderFactoryDependency;
        }

        public bool IsCompleteLayerOrder(PoseLayerKind[] order)
        {
            return _genericPoseLayerOrder.IsComplete(order, _humanoidLayerOrderFactory.DefaultLayerOrder());
        }
    }
}
