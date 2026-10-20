using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow
{
    /// <summary>Что держит в руке существо, начавшее бросок: тело и запуск действия, в котором его схватили.</summary>
    /// <remarks>
    /// Нулевой <c>BodyNetworkId</c> — рука схватила пустоту. По запуску видно, что действие сменилось и тело пора отпустить.
    /// </remarks>
    [Game]
    public sealed class HoldingBodyComponent : IComponent
    {
        public uint BodyNetworkId;
        public uint ActionInstanceId;

        /// <summary>Действие, в которое существо переходит, оставшись с пустой рукой.</summary>
        public ushort EmptyHandActionId;
    }

    /// <summary>Тело выбрано рукой другого существа или висит в ней и само не ходит.</summary>
    /// <remarks>
    /// Точка — в осях держащего от его ступней; сервер поз не знает. Зрителю — ради позы висящего.
    /// </remarks>
    [Game, Replicated]
    public sealed class HeldBodyComponent : IComponent
    {
        public uint HolderNetworkId;

        /// <summary>Где тело было в миг захвата: оттуда рука поднимает его к точке держания.</summary>
        public float3 GrabbedFrom;

        /// <summary>Где висят ступни тела, в осях держащего от его ступней.</summary>
        public float3 HoldPoint;

        /// <summary>Когда рука берёт тело. До этого выбранное тело ждёт на месте и собой не управляет.</summary>
        public uint GrabbedAtTick;

        public int LiftTicks;
    }

    /// <summary>Брошенное тело летит своим толчком, пока не коснётся земли или воды.</summary>
    /// <remarks>Зрителю — ради позы кувырка; поля не меняются в полёте, кроме одного попадания.</remarks>
    [Game, Replicated]
    public sealed class ThrownBodyComponent : IComponent
    {
        public uint ThrowerNetworkId;
        public ushort HitEffectSetId;
        public ushort LandingEffectSetId;
        public uint LaunchedAtTick;
        public bool HasHit;
    }

    /// <summary>Своё вожак может схватить и бросить это существо.</summary>
    [Game]
    public sealed class ThrowableComponent : IComponent
    {
    }

    /// <summary>Рука тянется: выбрать ближайшее к ней своё бросаемое тело и схватить, когда дотянется.</summary>
    [Game]
    public sealed class GrabBodyRequestComponent : IComponent
    {
        public uint HolderNetworkId;
        public float Reach;

        /// <summary>Откуда меряется досягаемость руки, в осях держащего от его ступней.</summary>
        public float3 HandPoint;

        public float3 HoldPoint;

        /// <summary>Сколько тиков рука тянется к выбранному телу: всё это время оно ждёт на месте.</summary>
        public int ReachTicks;

        public int LiftTicks;
        public ushort EmptyHandActionId;
    }

    /// <summary>Бросить то, что держит рука, в цель действия.</summary>
    [Game]
    public sealed class ThrowHeldBodyRequestComponent : IComponent
    {
        public uint HolderNetworkId;
        public float LaunchAngleDegrees;
        public float MaxLaunchSpeed;
        public float LeadShare;
        public int MaxLeadTicks;
        public ushort HitEffectSetId;
        public ushort LandingEffectSetId;
    }
}
