using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Кисть держащего приходит к шкирке тела, а схваченное тело висит на видимой кисти; отпущенное плавно возвращается на своё место.</summary>
    /// <remarks>
    /// Сервер ведёт тело к точке держания своим путём, а зритель видит его ещё и с запаздыванием сглаживания, тогда как поза
    /// держащего идёт по нынешнему тику: тело отставало бы от кисти. Поэтому до захвата кисть тянется к телу, где бы оно
    /// ни стояло, а с захвата тело целиком на кисти — зазора нет ни в один кадр. На подъёме показ идёт дугой дорожки,
    /// а сервер — прямой; на весу точка держания сервера совпадает с показанной, и коробки попадания остаются на теле.
    /// </remarks>
    public sealed class HeldBodyPlacement
    {
        private const float NONE = 0f;
        private const float WHOLE = 1f;

        private Vector3 _lastShown;
        private bool _isOnHand;
        private Vector3 _releaseOffset;
        private float _releaseShare;

        /// <summary>Где кисть держит тело, ступни которого стоят в <paramref name="feet"/>: на шкирке.</summary>
        public static Vector3 ScruffOf(Vector3 feet, Quaternion holderRotation, float bodyScale, CharacterCarriedPoseSettings settings)
        {
            return feet - holderRotation * HandToFeetOf(bodyScale, settings);
        }

        /// <summary>Насколько кисть держащего тянется к шкирке тела вместо своей дорожки.</summary>
        /// <remarks>
        /// С начала действия доля растёт, и в тик захвата кисть ровно на шкирке. За подъём доля спадает: кисть с телом
        /// плавно уходит с места захвата на дугу дорожки.
        /// </remarks>
        public static float ReachShareOf(in HeldBodyComponent held, uint actionStartTick, uint tick, float alpha)
        {
            float ticksSinceGrab = (int)(tick - held.GrabbedAtTick) + alpha;

            if (ticksSinceGrab < 0f)
            {
                int reachTicks = math.max(1, (int)(held.GrabbedAtTick - actionStartTick));

                return math.smoothstep(NONE, WHOLE, WHOLE + ticksSinceGrab / reachTicks);
            }

            return WHOLE - math.smoothstep(NONE, WHOLE, ticksSinceGrab / math.max(1, held.LiftTicks));
        }

        public void HangOnHand(Transform bodyRoot, Transform hand, Quaternion holderRotation, float bodyScale, CharacterCarriedPoseSettings settings)
        {
            Vector3 hanging = hand.position + holderRotation * HandToFeetOf(bodyScale, settings);

            bodyRoot.position = hanging;
            _lastShown = hanging;
            _isOnHand = true;
            _releaseShare = NONE;
        }

        /// <summary>Тело больше не в руке: показ за <see cref="CharacterCarriedPoseSettings.HandReleaseSeconds"/> сходится с его местом.</summary>
        public void LeaveHand(Transform bodyRoot, float deltaTime, CharacterCarriedPoseSettings settings)
        {
            if (_isOnHand)
            {
                _releaseOffset = _lastShown - bodyRoot.position;
                _releaseShare = WHOLE;
                _isOnHand = false;
            }

            if (_releaseShare <= NONE)
                return;

            bodyRoot.position += _releaseOffset * math.smoothstep(NONE, WHOLE, _releaseShare);
            _releaseShare = Mathf.MoveTowards(_releaseShare, NONE, deltaTime / settings.HandReleaseSeconds);
        }

        public void Reset()
        {
            _isOnHand = false;
            _releaseShare = NONE;
        }

        /// <remarks>Ниже на высоту шкирки и чуть впереди кисти: кулак не закрывает морду.</remarks>
        private static Vector3 HandToFeetOf(float bodyScale, CharacterCarriedPoseSettings settings)
        {
            return new Vector3(0f, -settings.HangPivotHeight, settings.HangAhead) * bodyScale;
        }
    }
}
