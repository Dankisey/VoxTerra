using System;
using _Project.Code.Client.Presentation.Combat.Feedback;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    [Serializable]
    public sealed class VoxelBurstActionVisualData : ActionVisualData
    {
        [Tooltip("Where on the body the burst appears. It does not follow the bone afterwards.")]
        [SerializeField] private ActionVisualPoint _point = new ActionVisualPoint();

        [Tooltip("How the burst looks: cube count, size, colour, speed and lifetime.")]
        [SerializeField] private SparkVisual _burst = new SparkVisual();

        public VoxelBurstActionVisualData()
        {
        }

        public VoxelBurstActionVisualData(ActionVisualPoint point, SparkVisual burst)
        {
            _point = point;
            _burst = burst;
        }

        public ActionVisualPoint Point => _point;
        public SparkVisual Burst => _burst;
    }
}
