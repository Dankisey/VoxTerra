using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Unity.Mathematics;

namespace _Project.Code.Shared.AI
{
    /// <summary>Снимок того, что существо знает о себе и о мире в момент решения.</summary>
    public struct MobSituation
    {
        public uint Tick;
        public int WorldSeed;
        public uint NetworkId;

        /// <summary>Где стоят ступни.</summary>
        public float3 Position;

        /// <summary>Доля здоровья от полного, от 0 до 1.</summary>
        public float HealthShare;

        public byte CombatPhase;

        /// <summary>Есть ли у существа дом. У бродячего его нет.</summary>
        public bool HasHome;

        public float3 Home;

        /// <summary>Помнит ли существо врага, за которым охотится.</summary>
        public bool HasTarget;

        public bool SeesTarget;

        /// <summary>Где враг: сейчас, если виден или ещё чуется, иначе — где видели последний раз.</summary>
        public float3 TargetPosition;

        /// <summary>Сдвиг взгляда от врага в замахе удара: упреждение строки атаки — туда, где враг будет к удару. Ноль — на врага.</summary>
        public float3 StrikeLead;

        /// <summary>Идёт ли своё боевое действие: замах, удар или отход.</summary>
        public bool IsActing;

        /// <summary>Доля скорости, с которой идущее действие ведёт за врагом (торнадо); ноль — действие на месте или его нет.</summary>
        public float ChaseSpeedShare;

        /// <summary>Курс, которым действие ведёт прямо, без поворотов и обхода (рывок); ноль — ход за врагом.</summary>
        public float3 ChaseCourse;

        public uint TargetNetworkId;

        /// <summary>Доходит ли до врага последний путь, найденный к нему.</summary>
        public MobTargetReach TargetReach;

        public uint StateEnteredAtTick;

        /// <summary>Может ли начать атаку прямо сейчас: жив, не прерван, действие свободно и хоть одна строка таблицы готова (<see cref="ReadyAttacks"/>).</summary>
        public bool CanStartAttack;

        /// <summary>Таблица атак вида; читать вместе с <see cref="ReadyAttacks"/>.</summary>
        public IReadOnlyList<MobAttackOption> Attacks;

        /// <summary>Строки таблицы, которые можно начать прямо сейчас — не на откате и, если строка проверяет досягаемость, с врагом в объёме удара: бит на строку.</summary>
        public uint ReadyAttacks;

        /// <summary>Самая дальняя дистанция начала атаки по таблице, метры.</summary>
        public float AttackReach;

        /// <summary>Начатый выстрел ещё натягивается: до выпуска можно стоять или отходить спиной.</summary>
        public bool IsDrawingShot;

        /// <summary>Разрешила ли стая атаковать нынешнего врага. Существо без стаи всегда имеет разрешение.</summary>
        public bool HasAttackPermission;

        /// <summary>На каком расстоянии по горизонтали ждёт очереди на атаку, метры.</summary>
        public float AttackWaitDistance;

        /// <summary>Дошло ли до точки, куда шло, или дальше пути нет.</summary>
        public bool HasArrived;

        /// <summary>Дошёл до конца недостижимого пути к нынешней точке движения: дальше отойти нельзя.</summary>
        public bool IsMoveBlocked;

        /// <summary>Летает ли существо: высоту его цели задаёт решение, а не земля под ней.</summary>
        public bool IsFlying;

        /// <summary>Стреляющему мешает свой: ко всем точкам на теле врага на линии огня стоит не-враг.</summary>
        public bool IsShotBlocked;

        /// <summary>Куда шагнуть, чтобы открыть линию огня: единичное направление по земле прочь от мешающего.</summary>
        public float3 ShotStepAside;

        public uint TicksInState => Tick - StateEnteredAtTick;

        /// <summary>Тот же снимок, но в состоянии с другим тиком входа: им смотрит только что начатое состояние.</summary>
        public MobSituation InStateSince(uint enteredAtTick)
        {
            MobSituation copy = this;
            copy.StateEnteredAtTick = enteredAtTick;

            return copy;
        }
    }
}
