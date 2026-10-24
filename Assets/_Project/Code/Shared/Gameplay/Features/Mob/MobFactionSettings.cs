using System;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    [Serializable]
    public sealed class MobFactionSettings
    {
        [SerializeField] private MobFaction _faction = MobFaction.Creatures;
        [Tooltip("How different members of this faction treat one another. Neutral by default.")]
        [SerializeField] private MobFactionRelation _withinFactionRelation = MobFactionRelation.Neutral;

        public MobFactionSettings()
        {
        }

        public MobFactionSettings(MobFaction faction)
        {
            _faction = faction;
        }

        public MobFaction Faction => _faction;
        public MobFactionRelation WithinFactionRelation => _withinFactionRelation;

        public MobFactionSettings WithWithinFactionRelation(MobFactionRelation relation)
        {
            _withinFactionRelation = relation;

            return this;
        }
    }
}
