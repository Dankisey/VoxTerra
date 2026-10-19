using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Pack.Systems
{
    /// <remarks>
    /// Группы лагерей (<see cref="FixedPackComponent"/>) система не трогает: их состав держит спавн.
    /// Старые сущности стаи остаются до Cleanup: RegisterPackTargetsSystem ещё читает их исходную память.
    /// Каждая группа держит список своих участников: проверка слияния перебирает пары только двух групп.
    /// </remarks>
    public sealed class AssignMobPacksSystem : IExecuteSystem, ICleanupSystem
    {
        private const float JOIN_DISTANCE = 16f;
        private const float LEAVE_DISTANCE = 24f;
        private const int FIRST_MEMBER = 0;
        private const int SINGLE_MEMBER = 1;
        private const int NOT_A_MEMBER = -1;
        private const int FIXED_MEMBER = -2;

        private readonly List<GameEntity> _mobBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _packBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _changedBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _members = new List<GameEntity>();
        private readonly List<uint> _oldPackIds = new List<uint>();
        private readonly List<int> _parents = new List<int>();
        private readonly List<List<int>> _groupMembers = new List<List<int>>();
        private readonly List<uint> _groupPackIds = new List<uint>();
        private readonly List<int> _memberIndexByMob = new List<int>();
        private readonly Dictionary<uint, int> _keeperByPackId = new Dictionary<uint, int>();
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

            for (int mobIndex = 0; mobIndex < mobs.Count; mobIndex++)
            {
                GameEntity mob = mobs[mobIndex];
                int memberIndex = _memberIndexByMob[mobIndex];

                if (memberIndex == FIXED_MEMBER)
                    continue;

                uint packId = memberIndex == NOT_A_MEMBER ? MobSpawn.NO_PACK : _groupPackIds[RootOf(memberIndex)];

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
            _oldPackIds.Clear();
            _parents.Clear();
            _groupPackIds.Clear();
            _memberIndexByMob.Clear();
            _keeperByPackId.Clear();

            foreach (GameEntity mob in mobs)
            {
                if (IsInFixedPack(mob))
                {
                    _memberIndexByMob.Add(FIXED_MEMBER);

                    continue;
                }

                MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);
                bool canJoin = species != null && species.Behaviour != null;

                if (canJoin == false)
                {
                    _memberIndexByMob.Add(NOT_A_MEMBER);

                    continue;
                }

                uint oldPackId = mob.mobPackId.Value;

                if (oldPackId != MobSpawn.NO_PACK && _game.GetEntityWithPackId(oldPackId) == null)
                    oldPackId = MobSpawn.NO_PACK;

                int memberIndex = _members.Count;
                _memberIndexByMob.Add(memberIndex);
                _parents.Add(memberIndex);
                _members.Add(mob);
                _oldPackIds.Add(oldPackId);
                _groupPackIds.Add(MobSpawn.NO_PACK);
                StartGroupOf(memberIndex);

                if (oldPackId != MobSpawn.NO_PACK)
                    _keeperByPackId.TryAdd(oldPackId, memberIndex);
            }
        }

        private void StartGroupOf(int memberIndex)
        {
            if (_groupMembers.Count == memberIndex)
                _groupMembers.Add(new List<int>());

            _groupMembers[memberIndex].Clear();
            _groupMembers[memberIndex].Add(memberIndex);
        }

        private void JoinNeighbours()
        {
            for (int left = FIRST_MEMBER; left < _members.Count; left++)
            {
                for (int right = left + SINGLE_MEMBER; right < _members.Count; right++)
                {
                    int leftRoot = RootOf(left);
                    int rightRoot = RootOf(right);

                    if (leftRoot == rightRoot)
                        continue;

                    // Расстояние дешевле сравнения сторон: дальние пары отсеиваются первыми.
                    bool wasSamePack = _oldPackIds[left] != MobSpawn.NO_PACK && _oldPackIds[left] == _oldPackIds[right];
                    float range = wasSamePack ? LEAVE_DISTANCE : JOIN_DISTANCE;
                    float distanceSquared = math.distancesq(_members[left].position.Value, _members[right].position.Value);

                    if (distanceSquared > range * range)
                        continue;

                    if (CanMergeGroups(leftRoot, rightRoot) == false)
                        continue;

                    MergeGroups(math.min(leftRoot, rightRoot), math.max(leftRoot, rightRoot));
                }
            }
        }

        private bool CanMergeGroups(int leftRoot, int rightRoot)
        {
            foreach (int left in _groupMembers[leftRoot])
            {
                foreach (int right in _groupMembers[rightRoot])
                {
                    if (PackGroupRules.CanShare(_members[left], _members[right], _relations) == false)
                        return false;
                }
            }

            return true;
        }

        private void MergeGroups(int keptRoot, int absorbedRoot)
        {
            _parents[absorbedRoot] = keptRoot;
            _groupMembers[keptRoot].AddRange(_groupMembers[absorbedRoot]);
            _groupMembers[absorbedRoot].Clear();
        }

        private void AssignGroupIds()
        {
            for (int root = FIRST_MEMBER; root < _members.Count; root++)
            {
                int groupSize = _groupMembers[root].Count;

                if (groupSize == 0)
                    continue;

                uint packId = KeptPackIdOf(root);
                bool hasPreviousPack = _oldPackIds[root] != MobSpawn.NO_PACK;
                bool needsNewPack = packId == MobSpawn.NO_PACK && (groupSize > SINGLE_MEMBER || hasPreviousPack);

                if (needsNewPack)
                    packId = _packsFactory.Create().packId.Value;

                _groupPackIds[root] = packId;
            }
        }

        /// <remarks>Прежний номер достаётся ветке, где стоит его первый по NetworkId участник.</remarks>
        private uint KeptPackIdOf(int root)
        {
            uint keptId = MobSpawn.NO_PACK;

            foreach (int index in _groupMembers[root])
            {
                uint oldPackId = _oldPackIds[index];
                bool canKeep = oldPackId != MobSpawn.NO_PACK && RootOf(_keeperByPackId[oldPackId]) == root;

                if (canKeep && (keptId == MobSpawn.NO_PACK || oldPackId < keptId))
                    keptId = oldPackId;
            }

            return keptId;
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

        private bool IsInFixedPack(GameEntity mob)
        {
            GameEntity pack = _game.GetEntityWithPackId(mob.mobPackId.Value);

            return pack != null && pack.hasFixedPack;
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
