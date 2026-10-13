using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <remarks>
    /// Хвост отстаёт от разворота, а не выносится наружу: корпус уже повернул, а кончик ещё летит, куда летел.
    /// Повороты кладутся от позы покоя кости, поэтому не копятся, а сама кость — ребёнок таза: наклон
    /// корпуса на уступе и волна галопа уносят хвост с собой.
    /// </remarks>
    public sealed class TailMotion
    {
        private const float FULL_TURN = 2f * math.PI;
        private const float NO_TIME = 0f;
        private const float NO_TURN = 0f;
        private const float FULL_SHARE = 1f;

        private float _liftDegrees;
        private float _swingDegrees;
        private float _previousYaw;
        private bool _hasPreviousYaw;

        /// <summary>Поворот хвоста в осях существа из уже продвинутого состояния.</summary>
        public Quaternion TurnInCreatureAxes
        {
            get
            {
                Quaternion lift = Quaternion.AngleAxis(_liftDegrees, Vector3.right);
                Quaternion swing = Quaternion.AngleAxis(_swingDegrees, Vector3.up);

                return swing * lift;
            }
        }

        /// <summary>Продвигает подъём и запаздывание хвоста, не меняя кость.</summary>
        public void Advance(CreatureBody body, float deltaTime)
        {
            TailAnimationSettings settings = body.Species.Tail;
            float yaw = MovementStep.YawOf(body.Rig.transform.rotation);
            float turnRate = TurnRateOf(yaw, deltaTime);
            float3 velocity = body.Feet.BodyVelocity;
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float runShare = math.saturate(speed / settings.FullLiftSpeed);
            float strideBob = settings.StrideBobDegrees * runShare * math.sin(FULL_TURN * body.Feet.GaitPhase);
            float wantedLift = settings.RunLiftDegrees * runShare + strideBob;
            float turnShare = math.clamp(math.degrees(turnRate) / settings.FullSwingTurnSpeed, -FULL_SHARE, FULL_SHARE);

            // Поворот вокруг оси вверх на плюс уводит хвост, торчащий назад, влево; разворот вправо — на плюс.
            float wantedSwing = -settings.TurnSwingDegrees * turnShare;

            _liftDegrees = FootStepper.SmoothedScalar(_liftDegrees, wantedLift, deltaTime, settings.TimeConstant);
            _swingDegrees = FootStepper.SmoothedScalar(_swingDegrees, wantedSwing, deltaTime, settings.TimeConstant);
        }

        public void Apply(CreatureBody body, float deltaTime)
        {
            Advance(body, deltaTime);

            body.Rig.TurnFromRest(CreatureBone.Tail, TurnInCreatureAxes);
        }

        private float TurnRateOf(float yaw, float deltaTime)
        {
            bool canMeasure = _hasPreviousYaw && deltaTime > NO_TIME;
            float turnRate = canMeasure ? FootStepper.WrappedAngle(yaw - _previousYaw) / deltaTime : NO_TURN;

            _previousYaw = yaw;
            _hasPreviousYaw = true;

            return turnRate;
        }
    }
}
