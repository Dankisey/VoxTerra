using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Hands
{
    public sealed class HandShapeBlend
    {
        private const int SHAPE_COUNT = (int)HandShape.Open + 1;
        private const float FULL_WEIGHT = 1f;

        private readonly float[] _weights = new float[SHAPE_COUNT];

        public HandShapeBlend()
        {
            Reset();
        }

        public Vector3 Index { get; private set; }

        public Vector3 Middle { get; private set; }

        public Vector3 Little { get; private set; }

        public Vector3 Thumb { get; private set; }

        public void Advance(HandShape target, float deltaTime, HandShapeSettings settings)
        {
            MoveWeightsTowards(target, deltaTime / settings.BlendSeconds);
            BlendAngles(settings);
        }

        public void Reset()
        {
            for (int index = 0; index < SHAPE_COUNT; index++)
                _weights[index] = 0f;

            _weights[(int)HandShape.Relaxed] = FULL_WEIGHT;
        }

        private void MoveWeightsTowards(HandShape target, float step)
        {
            int targetIndex = (int)target;
            float targetWeight = Mathf.MoveTowards(_weights[targetIndex], FULL_WEIGHT, step);
            float otherTotal = FULL_WEIGHT - _weights[targetIndex];
            float otherShare = otherTotal > 0f ? (FULL_WEIGHT - targetWeight) / otherTotal : 0f;

            for (int index = 0; index < SHAPE_COUNT; index++)
                _weights[index] = index == targetIndex ? targetWeight : _weights[index] * otherShare;
        }

        private void BlendAngles(HandShapeSettings settings)
        {
            Vector3 index = Vector3.zero;
            Vector3 middle = Vector3.zero;
            Vector3 little = Vector3.zero;
            Vector3 thumb = Vector3.zero;

            for (int shape = 0; shape < SHAPE_COUNT; shape++)
            {
                float weight = _weights[shape];

                if (weight <= 0f)
                    continue;

                HandShapeAngles angles = settings.AnglesOf((HandShape)shape);
                index += angles.Index * weight;
                middle += angles.Middle * weight;
                little += angles.Little * weight;
                thumb += angles.Thumb * weight;
            }

            Index = index;
            Middle = middle;
            Little = little;
            Thumb = thumb;
        }
    }
}
