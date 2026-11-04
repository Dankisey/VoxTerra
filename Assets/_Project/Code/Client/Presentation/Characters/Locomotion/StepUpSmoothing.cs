using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    // The simulation lifts a body onto a step in one tick; the shown body starts where it was and catches up.
    public sealed class StepUpSmoothing
    {
        private const float SHOWN_DROP = 0.01f;

        private readonly FootMotionMath _footMotionMath;
        private float3 _lastRoot;
        private bool _hasLastRoot;
        private float _drop;
        private float3 _direction;

        public StepUpSmoothing(FootMotionMath footMotionMathDependency)
        {
            _footMotionMath = footMotionMathDependency;
        }

        public float Drop => _drop;

        public bool IsSteppingUp => _drop > SHOWN_DROP;

        public float3 Direction => IsSteppingUp ? _direction : float3.zero;

        public void Advance(float3 root, bool isOnSupport, float scale, float deltaTime, BodyAnimationSettings settings)
        {
            _drop = _footMotionMath.SmoothedScalar(_drop, 0f, deltaTime, settings.StepUpCatchUpTimeConstant);

            if (_hasLastRoot)
                AddRiseOnSupport(root - _lastRoot, isOnSupport, settings.MaxStepUpRise * scale);

            _lastRoot = root;
            _hasLastRoot = true;
        }

        public void Reset()
        {
            _drop = 0f;
            _hasLastRoot = false;
        }

        private void AddRiseOnSupport(float3 moved, bool isOnSupport, float maxRise)
        {
            bool isStep = isOnSupport && moved.y > 0f && moved.y <= maxRise;

            if (isStep == false)
                return;

            _drop = math.min(_drop + moved.y, maxRise);
            float3 flat = new float3(moved.x, 0f, moved.z);

            if (math.lengthsq(flat) > math.EPSILON)
                _direction = math.normalize(flat);
        }
    }
}
