using System;
using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Entitas;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Pack;

namespace _Project.Code.Shared.Gameplay.Features.Pack.Systems
{
    public sealed class RegisterPackTargetsSystem : IExecuteSystem
    {
        private readonly List<GameEntity> _mobBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _packBuffer = new List<GameEntity>();
        private readonly List<SavedAlert> _savedAlerts = new List<SavedAlert>();
        private readonly PackMembers _members = new PackMembers();
        private readonly Comparison<GameEntity> _byId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly MobBrain _brain;
        private readonly IPackGroupRelations _relations;
        private readonly IGroup<GameEntity> _mobs;
        private readonly IGroup<GameEntity> _packs;

        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly MobTargetMemory _mobTargetMemory;
        private readonly PackGroupRules _packGroupRules;
        private readonly TeamRelation _teamRelation;

        public RegisterPackTargetsSystem(Contexts contexts, MobSettings settings, MobBrain brain, IPackGroupRelations relations,
            LivingEntityFinder livingEntityFinderDependency,
            MobTargetMemory mobTargetMemoryDependency,
            PackGroupRules packGroupRulesDependency,
            TeamRelation teamRelationDependency
        )
        {
            _livingEntityFinder = livingEntityFinderDependency;
            _mobTargetMemory = mobTargetMemoryDependency;
            _packGroupRules = packGroupRulesDependency;
            _teamRelation = teamRelationDependency;
            _game = contexts.game;
            _settings = settings;
            _brain = brain;
            _relations = relations;
            _mobs = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.MobPackId, GameMatcher.NetworkId, GameMatcher.MobSpeciesId).NoneOf(GameMatcher.Dead));
            _packs = _game.GetGroup(GameMatcher.PackId);
        }

        private struct SavedAlert
        {
            public uint PackId;
            public uint TargetId;
            public float3 Position;
            public uint SeenAtTick;
            public bool IsProvoked;
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> mobs = _mobs.GetEntities(_mobBuffer);
            mobs.Sort(_byId);
            _members.Read(mobs);
            List<GameEntity> packs = _packs.GetEntities(_packBuffer);
            ReadSavedAlerts(packs);

            foreach (GameEntity pack in packs)
            {
                List<GameEntity> members = _members.GetBufferFor(pack.packId.Value);

                if (members.Count == 0)
                    continue;

                RestoreMemory(pack, members);

                foreach (GameEntity mob in members)
                {
                    if (CanAlert(mob) == false)
                        continue;

                    if (TryFindAlert(mob, tick, out uint targetId, out float3 position, out uint seenAtTick, out bool isProvoked))
                    {
                        if (CanRemember(targetId, seenAtTick, isProvoked, members) == false)
                            continue;

                        bool hasNewerAlert = pack.hasPackTarget && pack.packTarget.SeenAtTick >= seenAtTick;

                        if (hasNewerAlert == false)
                            pack.ReplacePackTarget(targetId, position, seenAtTick, isProvoked);
                    }
                }
            }
        }

        private void ReadSavedAlerts(List<GameEntity> packs)
        {
            _savedAlerts.Clear();

            foreach (GameEntity pack in packs)
            {
                if (pack.hasPackTarget == false)
                    continue;

                PackTargetComponent target = pack.packTarget;
                _savedAlerts.Add(new SavedAlert
                {
                    PackId = pack.packId.Value,
                    TargetId = target.NetworkId,
                    Position = target.Position,
                    SeenAtTick = target.SeenAtTick,
                    IsProvoked = target.IsProvoked
                });
            }
        }

        private void RestoreMemory(GameEntity pack, List<GameEntity> members)
        {
            uint packId = pack.packId.Value;
            bool hasMemory = false;
            SavedAlert best = default(SavedAlert);

            foreach (SavedAlert alert in _savedAlerts)
            {
                bool isInherited = alert.PackId == packId || HasMemberFrom(alert.PackId, members);

                if (isInherited == false || CanRemember(alert.TargetId, alert.SeenAtTick, alert.IsProvoked, members) == false)
                    continue;

                if (hasMemory && IsBetter(alert, best) == false)
                    continue;

                best = alert;
                hasMemory = true;
            }

            if (hasMemory)
                pack.ReplacePackTarget(best.TargetId, best.Position, best.SeenAtTick, best.IsProvoked);
            else if (pack.hasPackTarget)
                pack.RemovePackTarget();
        }

        private bool CanRemember(uint targetId, uint seenAtTick, bool isProvoked, List<GameEntity> members)
        {
            GameEntity target = _livingEntityFinder.Find(_game, targetId);

            if (_mobTargetMemory.CanRemember(target, seenAtTick) == false)
                return false;

            bool hasMembers = false;

            foreach (GameEntity mob in members)
            {
                if (_livingEntityFinder.IsLiving(mob) == false)
                    continue;

                bool isHostile = isProvoked ? mob != target : _packGroupRules.IsHostile(mob, target, _relations);

                if (isHostile == false)
                    return false;

                hasMembers = true;
            }

            return hasMembers;
        }

        private bool HasMemberFrom(uint oldPackId, List<GameEntity> members)
        {
            foreach (GameEntity mob in members)
            {
                bool hasChanged = mob.hasMobPackChangedEvent && mob.mobPackChangedEvent.Value == oldPackId;

                if (hasChanged)
                    return true;
            }

            return false;
        }

        private bool IsBetter(SavedAlert candidate, SavedAlert current)
        {
            if (candidate.SeenAtTick != current.SeenAtTick)
                return candidate.SeenAtTick > current.SeenAtTick;

            if (candidate.TargetId != current.TargetId)
                return candidate.TargetId < current.TargetId;

            return candidate.PackId < current.PackId;
        }

        private bool CanAlert(GameEntity mob)
        {
            if (mob.hasMobBehaviourState == false)
                return false;

            MobBehaviourDefinition behaviour = _settings.SpeciesById(mob.mobSpeciesId.Value)?.Behaviour;

            return behaviour != null && _brain.IgnoresEnemies(behaviour, mob.mobBehaviourState.StateIndex) == false;
        }

        private bool TryFindAlert(GameEntity mob, uint tick, out uint targetId, out float3 position, out uint seenAtTick, out bool isProvoked)
        {
            bool hasFreshSight = mob.hasMobSight && tick >= mob.mobBehaviourState.NextDecisionTick;
            seenAtTick = tick;

            if (hasFreshSight)
            {
                targetId = mob.mobSight.NetworkId;
                position = mob.mobSight.Position;
                GameEntity seen = _livingEntityFinder.Find(_game, targetId);
                isProvoked = seen != null && _teamRelation.AreEnemiesBySide(mob, seen) == false;

                return seen != null;
            }

            bool hasFreshAttack = mob.hasMobAttackedBy && mob.mobAttackedBy.Tick == tick;
            targetId = hasFreshAttack ? mob.mobAttackedBy.NetworkId : 0u;
            position = hasFreshAttack ? mob.mobAttackedBy.Position : float3.zero;
            isProvoked = hasFreshAttack && mob.mobAttackedBy.IsProvoked;

            return hasFreshAttack && _livingEntityFinder.Find(_game, targetId) != null;
        }
    }
}
