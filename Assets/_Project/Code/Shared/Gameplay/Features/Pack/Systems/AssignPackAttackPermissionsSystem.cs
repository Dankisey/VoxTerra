using System;
using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Pack.Systems
{
    /// <summary>Удерживает места до конца действия и передаёт их следующему кругу по NetworkId.</summary>
    /// <remarks>
    /// Участник занимает столько мест, сколько стоит его вид. Вожак получает место первым, забирая ещё не начатые
    /// чужие; пока он ждёт, остальным новых мест нет. Место дороже всего бюджета выдаётся, только когда мест никто не держит.
    /// </remarks>
    public sealed class AssignPackAttackPermissionsSystem : IExecuteSystem, ICleanupSystem
    {
        private const int NO_PLACES = 0;
        private const int DEFAULT_TURN_COST = 1;

        private readonly List<GameEntity> _mobBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _packBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _queueBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _heldBuffer = new List<GameEntity>();
        private readonly List<SavedCursor> _savedCursors = new List<SavedCursor>();
        private readonly PackMembers _members = new PackMembers();
        private readonly Comparison<GameEntity> _byId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly Comparison<GameEntity> _byPackId = (left, right) => left.packId.Value.CompareTo(right.packId.Value);
        private readonly Comparison<GameEntity> _byQueue = (left, right) =>
        {
            int packOrder = left.packAttackCursor.PackId.CompareTo(right.packAttackCursor.PackId);

            return packOrder != 0 ? packOrder : left.packAttackCursor.Value.CompareTo(right.packAttackCursor.Value);
        };
        private readonly Comparison<GameEntity> _byGrant = (left, right) =>
        {
            int tickOrder = left.packAttackPermission.GrantedAtTick.CompareTo(right.packAttackPermission.GrantedAtTick);

            return tickOrder != 0 ? tickOrder : left.networkId.Value.CompareTo(right.networkId.Value);
        };
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly MobBrain _brain;
        private readonly IPackGroupRelations _relations;
        private readonly IGroup<GameEntity> _mobs;
        private readonly IGroup<GameEntity> _packs;
        private readonly IGroup<GameEntity> _queues;

        private struct SavedCursor
        {
            public uint PackId;
            public uint Value;
        }

        public AssignPackAttackPermissionsSystem(Contexts contexts, MobSettings settings, MobBrain brain, IPackGroupRelations relations)
        {
            _game = contexts.game;
            _settings = settings;
            _brain = brain;
            _relations = relations;
            _mobs = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.NetworkId, GameMatcher.MobPackId, GameMatcher.MobSpeciesId, GameMatcher.Position));
            _packs = _game.GetGroup(GameMatcher.PackId);
            _queues = _game.GetGroup(GameMatcher.PackAttackCursor);
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> mobs = _mobs.GetEntities(_mobBuffer);
            mobs.Sort(_byId);
            _members.Read(mobs);
            List<GameEntity> queues = _queues.GetEntities(_queueBuffer);
            queues.Sort(_byQueue);
            ReadCursors(queues);

            foreach (GameEntity mob in mobs)
                UpdatePermission(mob, tick);

            List<GameEntity> packs = _packs.GetEntities(_packBuffer);
            packs.Sort(_byPackId);

            foreach (GameEntity pack in packs)
            {
                uint packId = pack.packId.Value;
                List<GameEntity> members = _members.Of(packId);

                if (HasLivingMember(members) == false || HasQueue(packId, queues))
                    continue;

                uint cursor = InheritedCursorOf(members);
                GameEntity queue = _game.CreateEntity();
                queue.AddPackAttackCursor(cursor, packId);
                queues.Add(queue);
            }

            queues.Sort(_byQueue);
            uint keptPackId = MobSpawn.NO_PACK;

            foreach (GameEntity queue in queues)
            {
                uint packId = queue.packAttackCursor.PackId;
                bool isEmpty = _game.GetEntityWithPackId(packId) == null || HasLivingMember(_members.Of(packId)) == false;
                bool isDuplicate = packId == keptPackId;

                if (isEmpty || isDuplicate)
                    queue.Destroy();
                else
                    keptPackId = packId;
            }

            foreach (GameEntity queue in queues)
            {
                if (queue.isEnabled == false)
                    continue;

                uint packId = queue.packAttackCursor.PackId;
                List<GameEntity> members = _members.Of(packId);
                int limit = LimitOf(_game.GetEntityWithPackId(packId), members);
                TrimWaitingTurns(members, limit);
                Assign(queue, limit, members, tick);
            }
        }

        /// <remarks>Запоминает и короткую атаку, которая закончится в начале следующего тика до Execute.</remarks>
        public void Cleanup()
        {
            foreach (GameEntity mob in _mobs.GetEntities(_mobBuffer))
            {
                bool hasStarted = mob.hasPackAttackPermission && IsAttacking(mob);

                if (hasStarted && mob.packAttackPermission.HasStarted == false)
                {
                    PackAttackPermissionComponent permission = mob.packAttackPermission;
                    mob.ReplacePackAttackPermission(permission.TargetNetworkId, permission.GrantedAtTick, true);
                }
            }
        }

        private void UpdatePermission(GameEntity mob, uint tick)
        {
            if (mob.hasPackAttackPermission == false)
                return;

            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);
            bool hasPack = mob.mobPackId.Value != MobSpawn.NO_PACK && _game.GetEntityWithPackId(mob.mobPackId.Value) != null;
            bool isAttacking = IsAttacking(mob);

            if (hasPack && LivingEntityFinder.IsLiving(mob) && isAttacking)
            {
                PackAttackPermissionComponent permission = mob.packAttackPermission;

                if (permission.HasStarted == false)
                    mob.ReplacePackAttackPermission(permission.TargetNetworkId, permission.GrantedAtTick, true);

                return;
            }

            PackAttackPermissionComponent held = mob.packAttackPermission;
            bool isExpired = species == null || tick - held.GrantedAtTick >= (uint)species.AttackTurnTicks;
            bool stillWantsTurn = species != null && CanTakeTurn(mob, species, tick, out uint targetId) && targetId == held.TargetNetworkId;
            bool givesUp = hasPack == false || held.HasStarted || isExpired || stillWantsTurn == false;

            if (givesUp)
                mob.RemovePackAttackPermission();
        }

        /// <remarks>Выданное место занимает свободный и не атакующий участник, поэтому занятые места растут ровно на его цену.</remarks>
        private void Assign(GameEntity queue, int limit, List<GameEntity> members, uint tick)
        {
            int usedPlaces = UsedPlacesOf(members);
            bool isLeaderWaiting = false;

            foreach (GameEntity mob in members)
            {
                bool wantsLeaderTurn = mob.isPackLeader && mob.hasPackAttackPermission == false && CanTakeTurn(mob, tick);

                if (wantsLeaderTurn == false)
                    continue;

                int cost = TurnCostOf(mob);
                usedPlaces = TakeWaitingTurnsFor(members, cost, usedPlaces, limit);

                if (Fits(cost, usedPlaces, limit))
                {
                    Grant(mob, tick);
                    usedPlaces += cost;
                }
                else
                {
                    isLeaderWaiting = true;
                }
            }

            if (isLeaderWaiting == false)
                AssignInTurn(queue, limit, members, usedPlaces, tick);
        }

        private void AssignInTurn(GameEntity queue, int limit, List<GameEntity> members, int usedPlaces, uint tick)
        {
            PackAttackCursorComponent order = queue.packAttackCursor;
            uint cursor = order.Value;
            uint nextCursor = cursor;

            for (int pass = 0; pass < 2; pass++)
            {
                foreach (GameEntity mob in members)
                {
                    bool isAfterCursor = mob.networkId.Value > cursor;
                    bool belongsToPass = pass == 0 ? isAfterCursor : isAfterCursor == false;
                    bool needsTurn = mob.hasPackAttackPermission == false && mob.isPackLeader == false;

                    if (belongsToPass == false || needsTurn == false)
                        continue;

                    int cost = TurnCostOf(mob);

                    if (Fits(cost, usedPlaces, limit) == false || CanTakeTurn(mob, tick) == false)
                        continue;

                    Grant(mob, tick);
                    usedPlaces += cost;
                    nextCursor = mob.networkId.Value;
                }
            }

            if (nextCursor != cursor)
                queue.ReplacePackAttackCursor(nextCursor, order.PackId);
        }

        private void Grant(GameEntity mob, uint tick)
        {
            TryFindTarget(mob, tick, out uint targetId, out _);
            mob.ReplacePackAttackPermission(targetId, tick, false);
        }

        /// <summary>Снимает у не-вожаков ещё не начатые места, с последних выданных, пока цене не хватает мест.</summary>
        /// <returns>Занятые места после снятия.</returns>
        private int TakeWaitingTurnsFor(List<GameEntity> members, int cost, int usedPlaces, int limit)
        {
            if (Fits(cost, usedPlaces, limit))
                return usedPlaces;

            _heldBuffer.Clear();

            foreach (GameEntity mob in members)
            {
                bool holdsWaitingTurn = mob.hasPackAttackPermission && mob.isPackLeader == false && IsAttacking(mob) == false;

                if (holdsWaitingTurn && LivingEntityFinder.IsLiving(mob))
                    _heldBuffer.Add(mob);
            }

            _heldBuffer.Sort(_byGrant);

            for (int index = _heldBuffer.Count - 1; index >= 0 && Fits(cost, usedPlaces, limit) == false; index--)
            {
                GameEntity mob = _heldBuffer[index];
                usedPlaces -= TurnCostOf(mob);
                mob.RemovePackAttackPermission();
            }

            return usedPlaces;
        }

        private static bool Fits(int cost, int usedPlaces, int limit)
        {
            return usedPlaces == NO_PLACES || usedPlaces + cost <= limit;
        }

        private int TurnCostOf(GameEntity mob)
        {
            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);

            return species != null ? species.PackTurnCost : DEFAULT_TURN_COST;
        }

        private void ReadCursors(List<GameEntity> queues)
        {
            _savedCursors.Clear();

            foreach (GameEntity queue in queues)
            {
                _savedCursors.Add(new SavedCursor
                {
                    PackId = queue.packAttackCursor.PackId,
                    Value = queue.packAttackCursor.Value
                });
            }
        }

        private uint InheritedCursorOf(List<GameEntity> members)
        {
            uint sourcePackId = MobSpawn.NO_PACK;
            uint cursor = 0u;

            foreach (GameEntity mob in members)
            {
                bool hasSource = mob.hasMobPackChangedEvent && mob.mobPackChangedEvent.Value != MobSpawn.NO_PACK;

                if (hasSource == false)
                    continue;

                uint previousPackId = mob.mobPackChangedEvent.Value;

                if (sourcePackId != MobSpawn.NO_PACK && sourcePackId <= previousPackId)
                    continue;

                foreach (SavedCursor saved in _savedCursors)
                {
                    if (saved.PackId != previousPackId)
                        continue;

                    sourcePackId = previousPackId;
                    cursor = saved.Value;

                    break;
                }
            }

            return cursor;
        }

        /// <remarks>У группы лагеря свой бюджет; бродячая стая берёт наименьший предел участников.</remarks>
        private int LimitOf(GameEntity pack, List<GameEntity> members)
        {
            if (pack != null && pack.hasFixedPack)
                return pack.fixedPack.AttackBudget;

            int limit = int.MaxValue;

            foreach (GameEntity mob in members)
            {
                if (LivingEntityFinder.IsLiving(mob) == false)
                    continue;

                MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);

                if (species == null)
                    return 0;

                limit = math.min(limit, species.PackAttackLimit);
            }

            return limit == int.MaxValue ? 0 : limit;
        }

        private void TrimWaitingTurns(List<GameEntity> members, int limit)
        {
            _heldBuffer.Clear();
            int usedPlaces = NO_PLACES;

            foreach (GameEntity mob in members)
            {
                if (LivingEntityFinder.IsLiving(mob) == false)
                    continue;

                if (IsAttacking(mob))
                    usedPlaces += TurnCostOf(mob);
                else if (mob.hasPackAttackPermission)
                    _heldBuffer.Add(mob);
            }

            _heldBuffer.Sort(_byGrant);

            foreach (GameEntity mob in _heldBuffer)
            {
                int cost = TurnCostOf(mob);

                if (Fits(cost, usedPlaces, limit))
                    usedPlaces += cost;
                else
                    mob.RemovePackAttackPermission();
            }
        }

        private static bool HasQueue(uint packId, List<GameEntity> queues)
        {
            foreach (GameEntity queue in queues)
            {
                bool matches = queue.packAttackCursor.PackId == packId;

                if (matches)
                    return true;
            }

            return false;
        }

        private static bool HasLivingMember(List<GameEntity> members)
        {
            foreach (GameEntity mob in members)
            {
                if (LivingEntityFinder.IsLiving(mob))
                    return true;
            }

            return false;
        }

        private bool CanTakeTurn(GameEntity mob, uint tick)
        {
            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);

            return species != null && CanTakeTurn(mob, species, tick, out _);
        }

        private bool CanTakeTurn(GameEntity mob, MobSpeciesDefinition species, uint tick, out uint targetId)
        {
            targetId = 0u;
            bool canAct = LivingEntityFinder.IsLiving(mob) && mob.isCanPerformCombatActions && mob.hasMobBehaviourState;

            if (canAct == false || species.Behaviour == null)
                return false;

            if (_brain.IgnoresEnemies(species.Behaviour, mob.mobBehaviourState.StateIndex))
                return false;

            if (IsAttacking(mob) || TryFindTarget(mob, tick, out targetId, out float3 position) == false)
                return false;

            float distanceSquared = math.distancesq(mob.position.Value.xz, position.xz);

            return distanceSquared <= species.AttackApproachDistance * species.AttackApproachDistance;
        }

        private bool TryFindTarget(GameEntity mob, uint tick, out uint targetId, out float3 position)
        {
            targetId = 0u;
            position = float3.zero;
            uint observedAtTick = tick;
            MobBehaviourDefinition behaviour = _settings.SpeciesById(mob.mobSpeciesId.Value)?.Behaviour;

            if (mob.hasMobSight)
            {
                targetId = mob.mobSight.NetworkId;
                position = mob.mobSight.Position;
            }
            else if (mob.hasMobTarget)
            {
                targetId = mob.mobTarget.NetworkId;
                position = mob.mobTarget.LastSeenPosition;
                observedAtTick = mob.mobTarget.LastSeenTick;
            }
            else
            {
                GameEntity pack = _game.GetEntityWithPackId(mob.mobPackId.Value);

                if (pack == null || pack.hasPackTarget == false)
                    return false;

                bool isFresh = behaviour != null && tick - pack.packTarget.SeenAtTick <= (uint)behaviour.ForgetTargetAfterTicks;

                if (isFresh == false)
                    return false;

                targetId = pack.packTarget.NetworkId;
                position = pack.packTarget.Position;
                observedAtTick = pack.packTarget.SeenAtTick;
            }

            bool isIgnored = mob.hasMobIgnoredTarget && mob.mobIgnoredTarget.NetworkId == targetId && tick < mob.mobIgnoredTarget.UntilTick;
            GameEntity target = LivingEntityFinder.Find(_game, targetId);
            bool isHostile = MobTargetMemory.CanRemember(target, observedAtTick) && PackGroupRules.IsHostile(mob, target, _relations);
            bool isInChaseRange = MobChaseRange.IsWithinDistance(mob, target, behaviour);

            return isIgnored == false && isHostile && isInChaseRange;
        }

        private int UsedPlacesOf(List<GameEntity> members)
        {
            int usedPlaces = NO_PLACES;

            foreach (GameEntity mob in members)
            {
                bool holdsTurn = mob.hasPackAttackPermission || IsAttacking(mob);

                if (holdsTurn && LivingEntityFinder.IsLiving(mob))
                    usedPlaces += TurnCostOf(mob);
            }

            return usedPlaces;
        }

        private static bool IsAttacking(GameEntity mob)
        {
            return mob.hasCombatActionState && mob.combatActionState.Value.ActionId == (ushort)CombatActionId.CreatureAttack;
        }
    }
}
