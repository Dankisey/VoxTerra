using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Машет крыльями существа по своей фазе, а на земле складывает их.</summary>
    /// <remarks>
    /// Фаза идёт от времени, а не от пути: крыло машет и в зависании. Частота растёт со скоростью.
    /// Режим «в воздухе / на земле» приходит снаружи — существо, которое и летает, и ходит, переключает
    /// его само, а крылья только раскрываются и складываются вслед. Углы — от позы покоя, в которой
    /// крыло расправлено горизонтально, поэтому за кадры не копятся.
    /// </remarks>
    public sealed class WingMotion
    {
        private const float FULL_TURN = 2f * math.PI;
        private const float OPEN = 0f;
        private const float FOLDED = 1f;
        private const int SHOULDER = 0;
        private const int FOREARM = 1;

        private readonly WingAnimationSettings _settings;
        private readonly CreatureLimb[] _wings;

        private float _phase;
        private float _foldWeight;

        public WingMotion(WingAnimationSettings settings, IReadOnlyList<CreatureLimb> wings)
        {
            _settings = settings;
            _wings = new CreatureLimb[wings.Count];

            for (int index = 0; index < wings.Count; index++)
                _wings[index] = wings[index];
        }

        /// <summary>Доля текущего взмаха, от нуля до единицы. Ноль — крыло посередине и идёт вверх.</summary>
        public float Phase => _phase;

        /// <summary>Насколько крылья сложены: ноль — раскрыты в полёте, единица — сложены на земле.</summary>
        public float FoldWeight => _foldWeight;

        public void Advance(float flightSpeed, bool isGrounded, float deltaTime)
        {
            float flapsPerSecond = _settings.FlapsPerSecond + _settings.ExtraFlapsPerSpeed * flightSpeed;
            float wantedFold = isGrounded ? FOLDED : OPEN;

            if (isGrounded == false)
                _phase = Fraction(_phase + flapsPerSecond * deltaTime);

            _foldWeight = FootStepper.SmoothedScalar(_foldWeight, wantedFold, deltaTime, _settings.FoldTimeConstant);
        }

        public void Apply(CharacterRigView rig)
        {
            foreach (CreatureLimb wing in _wings)
            {
                for (int boneIndex = 0; boneIndex < wing.Bones.Length; boneIndex++)
                    rig.TurnFromRest(wing.Bones[boneIndex], TurnOf(wing.Side, boneIndex));
            }
        }

        /// <summary>Подъём кости над её родителем в полёте, в градусах. Вверх — положительный.</summary>
        /// <remarks>Плечо машет целиком, каждая следующая кость гнётся и отстаёт на долю взмаха.</remarks>
        public float LiftDegreesOf(int boneIndex)
        {
            float lagged = _phase - _settings.LagShare * boneIndex;
            float wave = math.sin(FULL_TURN * lagged);

            switch (boneIndex)
            {
                case SHOULDER:
                    return _settings.RaisedDegrees + _settings.FlapDegrees * wave;

                case FOREARM:
                    return _settings.ForearmBendDegrees * wave;

                default:
                    return _settings.HandBendDegrees * wave;
            }
        }

        private Quaternion TurnOf(CreatureBodySide side, int boneIndex)
        {
            float outward = side == CreatureBodySide.Left ? -1f : 1f;
            float lift = math.lerp(LiftDegreesOf(boneIndex), FoldedLiftDegreesOf(boneIndex), _foldWeight);
            float back = FoldedBackDegreesOf(boneIndex) * _foldWeight;

            // Подъём — вокруг оси вперёд, складывание — вокруг оси вверх, то есть в плоскости крыла.
            // Для правого крыла положительный угол поднимает и уводит назад, для левого — наоборот.
            Quaternion lifted = Quaternion.AngleAxis(lift * outward, Vector3.forward);
            Quaternion foldedBack = Quaternion.AngleAxis(back * outward, Vector3.up);

            return foldedBack * lifted;
        }

        /// <summary>Сложенное крыло висит вдоль тела: плечо опущено, остальные кости лежат на нём.</summary>
        private float FoldedLiftDegreesOf(int boneIndex)
        {
            return boneIndex == SHOULDER ? -_settings.FoldDroopDegrees : 0f;
        }

        private float FoldedBackDegreesOf(int boneIndex)
        {
            return boneIndex == FOREARM ? _settings.FoldBackDegrees : 0f;
        }

        private static float Fraction(float value)
        {
            return value - math.floor(value);
        }
    }
}
