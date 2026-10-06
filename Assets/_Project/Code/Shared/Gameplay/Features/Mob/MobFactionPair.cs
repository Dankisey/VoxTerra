using System;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Взаимное отношение двух разных фракций; отсутствие пары означает нейтральность.</summary>
    [Serializable]
    public sealed class MobFactionPair
    {
        [SerializeField] private MobFaction _first = MobFaction.Creatures;
        [SerializeField] private MobFaction _second = MobFaction.Players;
        [SerializeField] private MobFactionRelation _relation = MobFactionRelation.Neutral;

        public MobFaction First => _first;
        public MobFaction Second => _second;
        public MobFactionRelation Relation => _relation;

        public static MobFactionPair Create(MobFaction first, MobFaction second)
        {
            return new MobFactionPair { _first = first, _second = second };
        }

        public MobFactionPair WithRelation(MobFactionRelation relation)
        {
            _relation = relation;

            return this;
        }

        public bool IsBetween(MobFaction first, MobFaction second)
        {
            bool sameOrder = _first == first && _second == second;
            bool reverseOrder = _first == second && _second == first;

            return sameOrder || reverseOrder;
        }
    }
}
