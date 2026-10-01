using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Combat;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Сдвиг тела вдоль курса, которым существо показывает атаку: назад на замахе, вперёд на ударе.</summary>
    /// <remarks>
    /// Минимальный телеграф до настоящих поз существ: замах читается намерением, удар — выпадом.
    /// Цель сдвига задаёт фаза из моста, а тело догоняет её по кадрам, поэтому зритель, увидевший
    /// фазу на половину пинга позже, видит тот же выпад, только позже.
    /// </remarks>
    public sealed class MobAttackLunge
    {
        private const float AT_REST = 0f;

        private float _offset;

        /// <summary>Сдвиг вперёд в метрах на этот кадр; отрицательный — назад.</summary>
        public float Advance(CombatActionPhase phase, float deltaTime, MobLungeSettings settings)
        {
            float wanted = WantedOffsetOf(phase, settings);
            _offset = FootStepper.SmoothedScalar(_offset, wanted, deltaTime, settings.TimeConstant);

            return _offset;
        }

        private static float WantedOffsetOf(CombatActionPhase phase, MobLungeSettings settings)
        {
            return phase switch
            {
                CombatActionPhase.Windup => -settings.WindupPullBack,

                CombatActionPhase.Active => settings.StrikeLunge,

                _ => AT_REST
            };
        }
    }
}
