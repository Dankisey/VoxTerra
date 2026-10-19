using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    [CreateAssetMenu(fileName = "MobSettings", menuName = "CubePG/Mobs/Mob Settings")]
    public sealed class MobSettings : ScriptableObject
    {
        private const int DEFAULT_CORPSE_TICKS = 60;
        private const float DEFAULT_DEBUG_SPAWN_DISTANCE = 6f;
        private const float DEFAULT_REPATH_DISTANCE = 1.5f;
        private const int DEFAULT_REPATH_TICKS = 10;
        private const int DEFAULT_STUCK_TICKS = 30;
        private const float DEFAULT_STUCK_DISTANCE = 0.3f;
        private const float DEFAULT_ATTACK_START_MARGIN = 0.5f;
        private const float DEFAULT_ATTACK_CANCEL_MARGIN = 1.5f;

        [Tooltip("Every kind of creature that exists this session. A kind missing from the list does not exist for the game.")]
        [SerializeField] private List<MobSpeciesDefinition> _species = new List<MobSpeciesDefinition>();

        [Header("Mob factions")]
        [Tooltip("Faction membership is separate from player PvP teams. Players share the Players faction for all mob relations.")]
        [SerializeField] private List<MobFactionSettings> _factions = new List<MobFactionSettings>
        {
            MobFactionSettings.Create(MobFaction.Players),
            MobFactionSettings.Create(MobFaction.Creatures),
            MobFactionSettings.Create(MobFaction.Wildlife)
        };

        [Tooltip("Mutual relations between different factions. Unlisted pairs are neutral. Existing creatures are explicitly hostile to players.")]
        [SerializeField] private List<MobFactionPair> _factionRelations = new List<MobFactionPair>
        {
            MobFactionPair.Create(MobFaction.Creatures, MobFaction.Players).WithRelation(MobFactionRelation.Hostile)
        };

        [Tooltip("How long a dead creature stays in the world before it disappears for everybody, in ticks. 30 ticks are one second.")]
        [Header("Life")]
        [Min(0)] [SerializeField] private int _corpseTicks = DEFAULT_CORPSE_TICKS;

        [Header("Spawning")]
        [SerializeField] private MobSpawnSettings _spawning = new MobSpawnSettings();

        [Header("Following paths")]
        [Tooltip("How far the goal may move away from the end of the current path before the creature asks for a new one, in meters.")]
        [Min(0.1f)] [SerializeField] private float _repathDistance = DEFAULT_REPATH_DISTANCE;

        [Tooltip("Shortest time between two path requests of one creature, in ticks. 30 ticks are one second. A path search is the most expensive thing a creature does.")]
        [Min(1)] [SerializeField] private int _repathTicks = DEFAULT_REPATH_TICKS;

        [Tooltip("A creature that wants to move but got less than Stuck Distance farther in this many ticks counts as stuck and asks for a new path.")]
        [Min(1)] [SerializeField] private int _stuckTicks = DEFAULT_STUCK_TICKS;

        [Tooltip("How far a moving creature has to get within Stuck Ticks not to count as stuck, in meters.")]
        [Min(0f)] [SerializeField] private float _stuckDistance = DEFAULT_STUCK_DISTANCE;

        [Header("Attacks")]
        [Tooltip("An attack that checks reach starts only when the enemy's body is inside its strike volume grown forward and sideways by this much, in meters. The height of the volume stays as the strike judges it.")]
        [Min(0f)] [SerializeField] private float _attackStartMargin = DEFAULT_ATTACK_START_MARGIN;

        [Tooltip("A windup that follows the enemy and checks reach is called off, before its course locks, once the enemy's body is outside the strike volume grown by this much, in meters. Larger than the start margin: a small step back does not call it off.")]
        [Min(0f)] [SerializeField] private float _attackCancelMargin = DEFAULT_ATTACK_CANCEL_MARGIN;

        [Header("Debug")]
        [Tooltip("How far in front of the player the debug key puts a new creature, in meters.")]
        [Min(1f)] [SerializeField] private float _debugSpawnDistance = DEFAULT_DEBUG_SPAWN_DISTANCE;

        [Tooltip("Goblin the goblin debug key puts in front of the player, alone or as a pack of independent ones. Swap it to test another goblin.")]
        [SerializeField] private MobSpeciesDefinition _debugGoblinSpecies;

        [Tooltip("Kind the large creature debug key puts in front of the player, on its own and without a camp group.")]
        [SerializeField] private MobSpeciesDefinition _debugLargeSpecies;

        [Tooltip("Camp the camp debug key puts in front of the player, as one group with its leader roll and attack budget.")]
        [SerializeField] private MobCampDefinition _debugCamp;

        /// <summary>Все виды сессии; кого и где ставит мир, решают составы лагерей и список бродячих.</summary>
        public IReadOnlyList<MobSpeciesDefinition> Species => _species;
        public IReadOnlyList<MobFactionSettings> Factions => _factions;
        public IReadOnlyList<MobFactionPair> FactionRelations => _factionRelations;

        public int CorpseTicks => _corpseTicks;

        public MobSpawnSettings Spawning => _spawning;

        public float DebugSpawnDistance => _debugSpawnDistance;
        public MobSpeciesDefinition DebugGoblinSpecies => _debugGoblinSpecies;
        public MobSpeciesDefinition DebugLargeSpecies => _debugLargeSpecies;
        public MobCampDefinition DebugCamp => _debugCamp;
        public float RepathDistance => _repathDistance;
        public int RepathTicks => _repathTicks;
        public int StuckTicks => _stuckTicks;
        public float StuckDistance => _stuckDistance;
        public float AttackStartMargin => _attackStartMargin;
        public float AttackCancelMargin => _attackCancelMargin;

        public MobFactionSettings FactionById(MobFaction faction)
        {
            foreach (MobFactionSettings settings in _factions)
            {
                if (settings != null && settings.Faction == faction)
                    return settings;
            }

            return null;
        }

        public MobFactionRelation RelationBetween(MobFaction first, MobFaction second)
        {
            MobFactionSettings firstSettings = FactionById(first);
            MobFactionSettings secondSettings = FactionById(second);
            bool haveFactions = firstSettings != null && secondSettings != null;

            if (haveFactions == false)
                return MobFactionRelation.Hostile;

            if (first == second)
                return firstSettings.WithinFactionRelation;

            foreach (MobFactionPair pair in _factionRelations)
            {
                if (pair != null && pair.IsBetween(first, second))
                    return pair.Relation;
            }

            return MobFactionRelation.Neutral;
        }

        public ulong FriendlyMaskOf(MobFaction faction)
        {
            return MaskOf(faction, MobFactionRelation.Friendly);
        }

        public ulong HostileMaskOf(MobFaction faction)
        {
            return MaskOf(faction, MobFactionRelation.Hostile);
        }

        public void ApplyFactionsForAuthoring(List<MobFactionSettings> factions, List<MobFactionPair> relations)
        {
            _factions = new List<MobFactionSettings>(factions);
            _factionRelations = new List<MobFactionPair>(relations);
        }

        public MobSpeciesDefinition SpeciesById(ushort id)
        {
            foreach (MobSpeciesDefinition species in _species)
            {
                if (species != null && species.Id == id)
                    return species;
            }

            return null;
        }

        public void SetDebugSpawnsForAuthoring(MobSpeciesDefinition goblin, MobSpeciesDefinition largeSpecies, MobCampDefinition camp)
        {
            _debugGoblinSpecies = goblin;
            _debugLargeSpecies = largeSpecies;
            _debugCamp = camp;
        }

        public void AddSpeciesForAuthoring(MobSpeciesDefinition species)
        {
            if (species != null && _species.Contains(species) == false)
                _species.Add(species);
        }

        public void SetCorpseTicksForAuthoring(int corpseTicks)
        {
            _corpseTicks = corpseTicks;
        }

        public void SetSpawningForAuthoring(MobSpawnSettings spawning)
        {
            _spawning = spawning;
        }

        private ulong MaskOf(MobFaction faction, MobFactionRelation relation)
        {
            ulong mask = 0UL;

            foreach (MobFactionSettings other in _factions)
            {
                if (other != null && RelationBetween(faction, other.Faction) == relation)
                    mask |= MobFactionRules.BitOf(other.Faction);
            }

            return mask;
        }
    }
}
