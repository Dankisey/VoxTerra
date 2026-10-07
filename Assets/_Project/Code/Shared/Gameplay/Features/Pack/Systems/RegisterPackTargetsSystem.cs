using System;
using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Pack.Systems
{
    /// <summary>Сохраняет память при смене состава и передаёт стае свежий взгляд или удар.</summary>
    /// <remarks>Исходные PackTarget снимаются до изменений: слияние не меняет память одновременно отделившейся ветки.</remarks>
    public sealed class RegisterPackTargetsSystem : IExecuteSystem
    {
        private readonly List<GameEntity> _mobBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _packBuffer = new List<GameEntity>();
        private readonly List<SavedAlert> _savedAlerts = new List<SavedAlert>();
        private readonly Comparison<GameEntity> _byId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly MobBrain _brain;
        private readonly IPackGroupRelations _relations;
        private readonly IGroup<GameEntity> _mobs;
        private readonly IGroup<GameEntity> _packs;

        private struct SavedAlert
        {
            public uint PackId;
            public uint TargetId;
            public float3 Position;
            public uint SeenAtTick;
        }

        public RegisterPackTargetsSystem(Contexts contexts, MobSettings settings, MobBrain brain, IPackGroupRelations relations)
        {
            _game = contexts.game;
            _settings = settings;
            _brain = brain;
            _relations = relations;
            _mobs = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.MobPackId, GameMatcher.NetworkId, GameMatcher.MobSpeciesId).NoneOf(GameMatcher.Dead));
            _packs = _game.GetGroup(GameMatcher.PackId);
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> mobs = _mobs.GetEntities(_mobBuffer);
            mobs.Sort(_byId);
            List<GameEntity> packs = _packs.GetEntities(_packBuffer);
            ReadSavedAlerts(packs);

            foreach (GameEntity pack in packs)
            {
                if (HasMembers(pack.packId.Value, mobs) == false)
                    continue;

                RestoreMemory(pack, mobs);

                foreach (GameEntity mob in mobs)
                {
                    bool isMember = mob.mobPackId.Value == pack.packId.Value;

                    if (isMember == false || CanAlert(mob) == false)
                        continue;

                    if (TryFindAlert(mob, tick, out uint targetId, out float3 position, out uint seenAtTick))
                    {
                        if (CanRemember(pack.packId.Value, targetId, seenAtTick, mobs) == false)
                            continue;

                        bool hasNewerAlert = pack.hasPackTarget && pack.packTarget.SeenAtTick >= seenAtTick;

                        if (hasNewerAlert == false)
                            pack.ReplacePackTarget(targetId, position, seenAtTick);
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
                    SeenAtTick = target.SeenAtTick
                });
            }
        }

        private void RestoreMemory(GameEntity pack, List<GameEntity> mobs)
        {
            uint packId = pack.packId.Value;
            bool hasMemory = false;
            SavedAlert best = default(SavedAlert);

            foreach (SavedAlert alert in _savedAlerts)
            {
                bool isInherited = alert.PackId == packId || HasChangedMember(packId, alert.PackId, mobs);

                if (isInherited == false || CanRemember(packId, alert.TargetId, alert.SeenAtTick, mobs) == false)
                    continue;

                if (hasMemory && IsBetter(alert, best) == false)
                    continue;

                best = alert;
                hasMemory = true;
            }

            if (hasMemory)
                pack.ReplacePackTarget(best.TargetId, best.Position, best.SeenAtTick);
            else if (pack.hasPackTarget)
                pack.RemovePackTarget();
        }

        private bool CanRemember(uint packId, uint targetId, uint seenAtTick, List<GameEntity> mobs)
        {
            GameEntity target = LivingEntityFinder.Find(_game, targetId);

            if (MobTargetMemory.CanRemember(target, seenAtTick) == false)
                return false;

            bool hasMembers = false;

            foreach (GameEntity mob in mobs)
            {
                bool isMember = mob.mobPackId.Value == packId && LivingEntityFinder.IsLiving(mob);

                if (isMember == false)
                    continue;

                if (PackGroupRules.IsHostile(mob, target, _relations) == false)
                    return false;

                hasMembers = true;
            }

            return hasMembers;
        }

        private static bool HasChangedMember(uint packId, uint oldPackId, List<GameEntity> mobs)
        {
            foreach (GameEntity mob in mobs)
            {
                bool hasChanged = mob.mobPackId.Value == packId && mob.hasMobPackChangedEvent
                    && mob.mobPackChangedEvent.Value == oldPackId;

                if (hasChanged)
                    return true;
            }

            return false;
        }

        private static bool IsBetter(SavedAlert candidate, SavedAlert current)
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

        private bool TryFindAlert(GameEntity mob, uint tick, out uint targetId, out float3 position, out uint seenAtTick)
        {
            bool hasFreshSight = mob.hasMobSight && tick >= mob.mobBehaviourState.NextDecisionTick;

            if (hasFreshSight)
            {
                targetId = mob.mobSight.NetworkId;
                position = mob.mobSight.Position;
                seenAtTick = tick;

                return LivingEntityFinder.Find(_game, targetId) != null;
            }

            bool hasFreshAttack = mob.hasMobAttackedBy && mob.mobAttackedBy.Tick == tick;
            targetId = hasFreshAttack ? mob.mobAttackedBy.NetworkId : 0u;
            position = hasFreshAttack ? mob.mobAttackedBy.Position : float3.zero;
            seenAtTick = tick;

            return hasFreshAttack && LivingEntityFinder.Find(_game, targetId) != null;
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
