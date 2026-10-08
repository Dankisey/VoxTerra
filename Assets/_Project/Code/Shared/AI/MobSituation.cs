using Unity.Mathematics;

namespace _Project.Code.Shared.AI
{
    /// <summary>Снимок того, что существо знает о себе и о мире в момент решения.</summary>
    /// <remarks>
    /// Собирает его система решений из компонентов; дорогое — зрение по вокселям, путь — посчитано
    /// заранее своими системами. Кирпичи поведения читают только снимок и не трогают сущности:
    /// так одно и то же решение воспроизводится по данным, а не по состоянию объектов.
    /// </remarks>
    public struct MobSituation
    {
        public uint Tick;
        public int WorldSeed;
        public uint NetworkId;

        /// <summary>Где стоят ступни.</summary>
        public float3 Position;

        /// <summary>Доля здоровья от полного, от 0 до 1.</summary>
        public float HealthShare;

        /// <summary>Есть ли у существа дом. У бродячего его нет.</summary>
        public bool HasHome;

        public float3 Home;

        /// <summary>Помнит ли существо врага, за которым охотится.</summary>
        public bool HasTarget;

        /// <summary>Видит ли его прямо сейчас.</summary>
        public bool SeesTarget;

        /// <summary>Где враг: сейчас, если виден или ещё чуется, иначе — где видели последний раз.</summary>
        public float3 TargetPosition;

        public uint TargetNetworkId;

        /// <summary>Доходит ли до врага последний путь, найденный к нему.</summary>
        public MobTargetReach TargetReach;

        /// <summary>С какого тика существо в нынешнем состоянии.</summary>
        public uint StateEnteredAtTick;

        /// <summary>Может ли начать атаку прямо сейчас: жив, не прерван, действие свободно.</summary>
        public bool CanStartAttack;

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
