using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <remarks>
    /// Взмах несимметричный: вниз крыло идёт расправленным, вверх — сложенным в локте и запястье; одинаковый сгиб
    /// в обе стороны читался птичьим. Фаза идёт от времени: крыло машет и в зависании.
    /// </remarks>
    public sealed class WingMotion
    {
        private const float HALF = 0.5f;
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

        /// <summary>Доля текущего взмаха, от нуля до единицы. Ноль — крыло наверху и идёт вниз.</summary>
        public float Phase => _phase;

        /// <summary>Насколько крылья сложены на земле: ноль — раскрыты в полёте, единица — сложены.</summary>
        public float FoldWeight => _foldWeight;

        public void Advance(float flightSpeed, bool isGrounded, float deltaTime)
        {
            float flapsPerSecond = _settings.FlapsPerSecond + _settings.ExtraFlapsPerSpeed * flightSpeed;
            float wantedFold = isGrounded ? FOLDED : OPEN;

            if (isGrounded == false)
                _phase = Fraction(_phase + flapsPerSecond * deltaTime);

            _foldWeight = FootStepper.SmoothedScalar(_foldWeight, wantedFold, deltaTime, _settings.FoldTimeConstant);
        }

        /// <summary>Поворот кости крыла в осях существа; часы продвигает только Advance.</summary>
        public bool TryGetTurn(CreatureBone bone, out Quaternion turnInCreatureAxes)
        {
            turnInCreatureAxes = Quaternion.identity;
            bool hasTurn = false;

            foreach (CreatureLimb wing in _wings)
            {
                for (int boneIndex = 0; boneIndex < wing.Bones.Length; boneIndex++)
                {
                    if (wing.Bones[boneIndex] != bone)
                        continue;

                    turnInCreatureAxes = TurnOf(wing.Side, boneIndex);
                    hasTurn = true;
                }
            }

            return hasTurn;
        }

        /// <summary>Подъём плеча над позой покоя, в градусах: наверху взмаха — вверх, внизу — глубоко вниз.</summary>
        /// <remarks>Косинусная доводка у краёв: крыло тормозит перед разворотом, а не отскакивает от него.</remarks>
        public float ShoulderLiftDegrees()
        {
            float downstroke = _settings.DownstrokeShare;
            bool isGoingDown = _phase < downstroke;
            float progress = isGoingDown ? _phase / downstroke : (_phase - downstroke) / (1f - downstroke);
            float eased = (1f - math.cos(math.PI * progress)) * HALF;
            float top = _settings.TopDegrees;
            float bottom = -_settings.BottomDegrees;

            return isGoingDown ? math.lerp(top, bottom, eased) : math.lerp(bottom, top, eased);
        }

        /// <summary>Насколько крыло сложено в полёте: ноль на взмахе вниз, единица в середине взмаха вверх.</summary>
        /// <remarks>Складывание начинается чуть раньше нижней точки и кончается к верхней — крыло раскрывается под новый взмах вниз.</remarks>
        public float StrokeFold()
        {
            float foldStart = _settings.DownstrokeShare - _settings.FoldLeadShare;

            if (_phase < foldStart)
                return 0f;

            float progress = (_phase - foldStart) / (1f - foldStart);

            return math.sin(math.PI * progress);
        }

        private Quaternion TurnOf(CreatureBodySide side, int boneIndex)
        {
            float outward = side == CreatureBodySide.Left ? -1f : 1f;
            float strokeFold = StrokeFold();
            float lift = math.lerp(FlightLiftDegreesOf(boneIndex, strokeFold), FoldedLiftDegreesOf(boneIndex), _foldWeight);
            float back = math.lerp(FlightBackDegreesOf(boneIndex, strokeFold), FoldedBackDegreesOf(boneIndex), _foldWeight);
            float twist = FlightTwistDegreesOf(boneIndex, strokeFold) * (1f - _foldWeight);

            // Подъём — вокруг оси вперёд, заводка назад — вокруг оси вверх, то есть в плоскости крыла,
            // поворот ладонью вверх — вокруг оси вбок. Для правого крыла положительные углы поднимают
            // и уводят назад, для левого подъём и заводка зеркальны, а поворот ладонью вверх — нет.
            Quaternion foldedBack = Quaternion.AngleAxis(back * outward, Vector3.up);
            Quaternion lifted = Quaternion.AngleAxis(lift * outward, Vector3.forward);
            Quaternion twisted = Quaternion.AngleAxis(twist, Vector3.right);
            Quaternion turn = foldedBack * lifted * twisted;
            float pitchDegrees = _settings.RootPitchDegrees * (FOLDED - _foldWeight);
            bool hasRootPitch = boneIndex == SHOULDER && pitchDegrees != 0f;

            // Наклон перед взмахом опускает внутреннюю кромку к телу; дети наследуют его от плеча.
            if (hasRootPitch)
                turn = Quaternion.AngleAxis(pitchDegrees, Vector3.right) * turn;

            return turn;
        }

        private float FlightLiftDegreesOf(int boneIndex, float strokeFold)
        {
            switch (boneIndex)
            {
                case SHOULDER:
                    return ShoulderLiftDegrees();

                case FOREARM:
                    return 0f;

                default:
                    return _settings.HandCurlDegrees * strokeFold;
            }
        }

        private float FlightBackDegreesOf(int boneIndex, float strokeFold)
        {
            switch (boneIndex)
            {
                case SHOULDER:
                    return 0f;

                case FOREARM:
                    return _settings.ElbowFoldDegrees * strokeFold;

                default:
                    return _settings.WristFoldDegrees * strokeFold;
            }
        }

        private float FlightTwistDegreesOf(int boneIndex, float strokeFold)
        {
            return boneIndex > FOREARM ? _settings.HandTwistDegrees * strokeFold : 0f;
        }

        /// <summary>Сложенное на земле крыло висит вдоль тела: плечо опущено, остальные кости лежат на нём.</summary>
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
