using System;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.AI
{
    /// <summary>Что существо делает, пока находится в состоянии: стоит, бродит, гонится, бьёт.</summary>
    [Serializable]
    public abstract class MobActivityData
    {
        /// <summary>Не замечает врагов и забывает того, за кем шло, — например, по дороге домой.</summary>
        public virtual bool IgnoresEnemies => false;

        /// <summary>Статус, который кирпич накладывает: его обязан знать боевой каталог. Нет — <c>null</c>.</summary>
        public virtual StatusDefinition UsedStatus => null;

        /// <summary>Дальность атаки кирпича для совместимости состава стаи; ноль у небоевых действий.</summary>
        public virtual float AttackReach => 0f;

        /// <summary>Один раз при входе в состояние, до первого <see cref="Act"/>.</summary>
        public virtual void Enter(in MobSituation situation, ref MobDecision decision)
        {
        }

        /// <summary>Один раз при переходе из состояния в другое, до входа в новое.</summary>
        public virtual void Exit(in MobSituation situation, ref MobDecision decision)
        {
        }

        /// <summary>Каждое решение, пока существо в состоянии.</summary>
        public abstract void Act(in MobSituation situation, ref MobDecision decision);
    }
}
