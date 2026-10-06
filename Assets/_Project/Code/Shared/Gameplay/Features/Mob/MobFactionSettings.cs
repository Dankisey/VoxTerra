using System;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Отношение между разными участниками одной фракции.</summary>
    [Serializable]
    public sealed class MobFactionSettings
    {
        [SerializeField] private MobFaction _faction = MobFaction.Creatures;
        [Tooltip("How different members of this faction treat one another. Neutral by default.")]
        [SerializeField] private MobFactionRelation _withinFactionRelation = MobFactionRelation.Neutral;

        public MobFaction Faction => _faction;
        public MobFactionRelation WithinFactionRelation => _withinFactionRelation;

        public static MobFactionSettings Create(MobFaction faction)
        {
            return new MobFactionSettings { _faction = faction };
        }

        public MobFactionSettings WithWithinFactionRelation(MobFactionRelation relation)
        {
            _withinFactionRelation = relation;

            return this;
        }
    }
}
