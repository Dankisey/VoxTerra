using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Pack.Systems
{
    /// <summary>Объединяет совместимых соседей и разделяет удалившихся; единственный владелец состава стаи.</summary>
    /// <remarks>Старые сущности стаи остаются до Cleanup: RegisterPackTargetsSystem ещё читает их исходную память.</remarks>
    public sealed class AssignMobPacksSystem : IExecuteSystem, ICleanupSystem
    {
        private const float JOIN_DISTANCE = 16f;
        private const float LEAVE_DISTANCE = 24f;
        private const int FIRST_MEMBER = 0;
        private const int SINGLE_MEMBER = 1;

        private readonly List<GameEntity> _mobBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _packBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _changedBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _members = new List<GameEntity>();
        private readonly List<MobSpeciesDefinition> _species = new List<MobSpeciesDefinition>();
        private readonly List<uint> _oldPackIds = new List<uint>();
        private readonly List<int> _parents = new List<int>();
        private readonly List<int> _groupSizes = new List<int>();
        private readonly List<uint> _groupPackIds = new List<uint>();
        private readonly Comparison<GameEntity> _byId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly PackEntityFactory _packsFactory;
        private readonly IPackGroupRelations _relations;
        private readonly IGroup<GameEntity> _mobs;
        private readonly IGroup<GameEntity> _packs;
        private readonly IGroup<GameEntity> _changed;

        public AssignMobPacksSystem(Contexts contexts, MobSettings settings, PackEntityFactory packs, IPackGroupRelations relations)
        {
            _game = contexts.game;
            _settings = settings;
            _packsFactory = packs;
            _relations = relations;
            _mobs = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.NetworkId, GameMatcher.MobSpeciesId,
                GameMatcher.MobPackId, GameMatcher.Position, GameMatcher.MobFaction).NoneOf(GameMatcher.Dead));
            _packs = _game.GetGroup(GameMatcher.PackId);
            _changed = _game.GetGroup(GameMatcher.MobPackChangedEvent);
        }

        public void Execute()
        {
            List<GameEntity> mobs = _mobs.GetEntities(_mobBuffer);
            mobs.Sort(_byId);
            ReadMembers(mobs);
            JoinNeighbours();
            AssignGroupIds();

            foreach (GameEntity mob in mobs)
            {
                int index = _members.IndexOf(mob);
                uint packId = index < 0 ? MobSpawn.NO_PACK : _groupPackIds[RootOf(index)];

                if (mob.mobPackId.Value == packId)
                    continue;

                mob.ReplaceMobPackChangedEvent(mob.mobPackId.Value);
                mob.ReplaceMobPackId(packId);
            }
        }

        public void Cleanup()
        {
            foreach (GameEntity mob in _changed.GetEntities(_changedBuffer))
                mob.RemoveMobPackChangedEvent();

            List<GameEntity> mobs = _mobs.GetEntities(_mobBuffer);

            foreach (GameEntity pack in _packs.GetEntities(_packBuffer))
            {
                if (HasMembers(pack.packId.Value, mobs) == false)
                    pack.Destroy();
            }
        }

        private void ReadMembers(List<GameEntity> mobs)
        {
            _members.Clear();
            _species.Clear();
            _oldPackIds.Clear();
            _parents.Clear();
            _groupSizes.Clear();
            _groupPackIds.Clear();

            foreach (GameEntity mob in mobs)
            {
                MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);
                bool canJoin = species != null && species.Behaviour != null;

                if (canJoin == false)
                    continue;

                uint oldPackId = mob.mobPackId.Value;

                if (oldPackId != MobSpawn.NO_PACK && _game.GetEntityWithPackId(oldPackId) == null)
                    oldPackId = MobSpawn.NO_PACK;

                _parents.Add(_members.Count);
                _members.Add(mob);
                _species.Add(species);
                _oldPackIds.Add(oldPackId);
                _groupSizes.Add(0);
                _groupPackIds.Add(MobSpawn.NO_PACK);
            }
        }

        private void JoinNeighbours()
        {
            for (int left = FIRST_MEMBER; left < _members.Count; left++)
            {
                for (int right = left + SINGLE_MEMBER; right < _members.Count; right++)
                {
                    int leftRoot = RootOf(left);
                    int rightRoot = RootOf(right);

                    if (leftRoot == rightRoot || PackCompatibility.AreCompatible(_species[left], _species[right]) == false)
                        continue;

                    bool wasSamePack = _oldPackIds[left] != MobSpawn.NO_PACK && _oldPackIds[left] == _oldPackIds[right];
                    float range = wasSamePack ? LEAVE_DISTANCE : JOIN_DISTANCE;
                    float distanceSquared = math.distancesq(_members[left].position.Value, _members[right].position.Value);

                    if (distanceSquared > range * range)
                        continue;

                    if (CanMergeGroups(leftRoot, rightRoot) == false)
                        continue;

                    _parents[math.max(leftRoot, rightRoot)] = math.min(leftRoot, rightRoot);
                }
            }

            for (int index = FIRST_MEMBER; index < _members.Count; index++)
                _groupSizes[RootOf(index)]++;
        }

        private bool CanMergeGroups(int leftRoot, int rightRoot)
        {
            for (int left = FIRST_MEMBER; left < _members.Count; left++)
            {
                if (RootOf(left) != leftRoot)
                    continue;

                for (int right = FIRST_MEMBER; right < _members.Count; right++)
                {
                    if (RootOf(right) != rightRoot)
                        continue;

                    if (PackGroupRules.CanShare(_members[left], _members[right], _relations) == false)
                        return false;
                }
            }

            return true;
        }

        private void AssignGroupIds()
        {
            for (int root = FIRST_MEMBER; root < _members.Count; root++)
            {
                if (_groupSizes[root] == 0)
                    continue;

                uint packId = KeptPackIdOf(root);
                bool hasPreviousPack = _oldPackIds[root] != MobSpawn.NO_PACK;
                bool needsNewPack = packId == MobSpawn.NO_PACK && (_groupSizes[root] > SINGLE_MEMBER || hasPreviousPack);

                if (needsNewPack)
                    packId = _packsFactory.Create().packId.Value;

                _groupPackIds[root] = packId;
            }
        }

        private uint KeptPackIdOf(int root)
        {
            uint keptId = MobSpawn.NO_PACK;

            for (int index = FIRST_MEMBER; index < _members.Count; index++)
            {
                uint oldPackId = _oldPackIds[index];
                bool canKeep = RootOf(index) == root && oldPackId != MobSpawn.NO_PACK && KeeperRootOf(oldPackId) == root;

                if (canKeep && (keptId == MobSpawn.NO_PACK || oldPackId < keptId))
                    keptId = oldPackId;
            }

            return keptId;
        }

        private int KeeperRootOf(uint packId)
        {
            for (int index = FIRST_MEMBER; index < _members.Count; index++)
            {
                if (_oldPackIds[index] == packId)
                    return RootOf(index);
            }

            return -1;
        }

        private int RootOf(int index)
        {
            int root = index;

            while (_parents[root] != root)
                root = _parents[root];

            while (_parents[index] != index)
            {
                int previous = _parents[index];
                _parents[index] = root;
                index = previous;
            }

            return root;
        }

        private static bool HasMembers(uint packId, List<GameEntity> mobs)
        {
            foreach (GameEntity mob in mobs)
            {
                if (mob.mobPackId.Value == packId)
                    return true;
            }

            return false;
        }
    }
}
