using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Под каким наклоном из лука уйдёт стрела: поза поднимает лук по той же баллистике, что и выстрел.</summary>
    /// <remarks>
    /// Стрела летит не по взгляду, а дугой в точку под перекрестием, и в небо уходит примерно на 22°
    /// выше взгляда. Поза по одному взгляду держала стрелу ниже, чем та потом вылетала.
    ///
    /// <b>Пока тетиву тянут, лук целится под полный заряд.</b> По текущему заряду цель за пределом
    /// слабого выстрела давала бы скачок: сначала прямая линия, на границе досягаемости навес под 45°
    /// и только потом пологая дуга. После выпуска берётся заряд, с которым отпустили.
    /// </remarks>
    public static class BowLaunchPitch
    {
        private const float FULL_CHARGE = 1f;
        private const float MIN_HORIZONTAL_SPEED = 0.0001f;

        /// <param name="feet">Ступни стрелка; стрела выходит из той же точки груди, что у симуляции.</param>
        /// <param name="input">Команда с точкой под перекрестием. Зрителю хватает взгляда: точку найдёт луч по блокам.</param>
        /// <param name="pitch">Наклон в радианах, положительный смотрит вниз, как у взгляда.</param>
        /// <returns><c>false</c>, если выстрел этого действия не из заряда или без снаряда.</returns>
        public static bool TryOf(
            IWorld world,
            CombatAimParams aim,
            CombatActionDefinition shotAction,
            CombatActionState action,
            float3 feet,
            float height,
            InputCommand input,
            out float pitch
        )
        {
            pitch = 0f;

            ChargedShotCombatEffectData shot = ChargedShotOf(shotAction);

            if (shot == null || shot.Projectile == null)
                return false;

            float charge = ActionCharge.IsCharging(action)
                ? FULL_CHARGE
                : ChargedShots.ChargeAtRelease(shotAction, action);
            ProjectileLaunch launch = ProjectileLaunch.OfChargedShot(world, aim, shot, charge, feet, height, input);
            float3 velocity = launch.Velocity;
            float horizontalSpeed = math.max(math.length(velocity.xz), MIN_HORIZONTAL_SPEED);

            pitch = -math.atan2(velocity.y, horizontalSpeed);

            return true;
        }

        private static ChargedShotCombatEffectData ChargedShotOf(CombatActionDefinition shotAction)
        {
            if (shotAction == null)
                return null;

            foreach (ActionInstructionData instruction in shotAction.Instructions)
            {
                if (instruction == null)
                    continue;

                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is ChargedShotCombatEffectData shot)
                        return shot;
                }
            }

            return null;
        }
    }
}
