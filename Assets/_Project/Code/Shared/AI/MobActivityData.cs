using System;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.AI
{
    [Serializable]
    public abstract class MobActivityData
    {
        public virtual bool IgnoresEnemies => false;

        public virtual StatusDefinition UsedStatus => null;

        public virtual void Enter(in MobSituation situation, ref MobDecision decision)
        {
        }

        public virtual void Exit(in MobSituation situation, ref MobDecision decision)
        {
        }

        public abstract void Act(in MobSituation situation, ref MobDecision decision);
    }
}
