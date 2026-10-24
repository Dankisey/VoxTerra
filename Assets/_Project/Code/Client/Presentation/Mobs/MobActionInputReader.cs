using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    public sealed class MobActionInputReader
    {
        public HumanoidActionInput ActionInputOf(in CombatActionState state, ushort weaponId, bool isBow, bool isCombatMode = true)
        {
            CombatActionPhase phase = (CombatActionPhase)state.PhaseIndex;
            CombatActionPhase shownPhase = isBow ? BowPhaseOf(phase) : phase;
            CombatActionState shown = state;
            shown.PhaseIndex = (byte)shownPhase;
            return new HumanoidActionInput
            {
                HasVisibleAction = state.ActionId != (ushort)CombatActionId.None,
                VisibleAction = new VisibleCombatAction(
                    state.ActionId,
                    state.ComboIndex,
                    state.ActionInstanceId,
                    state.ActionStartedAtTick,
                    true,
                    (byte)shownPhase,
                    state.PhaseStartedAtTick,
                    state.PhaseEndsAtTick
                ),
                State = shown,
                IsCombatMode = isCombatMode,
                DodgeYaw = state.LockedYaw,
                EquippedWeaponId = weaponId
            };
        }

        public ProjectileDefinition ProjectileOf(CombatActionDefinition action)
        {
            if (action == null)
                return null;
            foreach (ActionInstructionData instruction in action.Instructions)
            {
                if (instruction == null)
                    continue;
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is SpawnProjectileCombatEffectData spawn)
                        return spawn.Projectile;
                }
            }

            return null;
        }

        private CombatActionPhase BowPhaseOf(CombatActionPhase phase)
        {
            switch (phase)
            {
                case CombatActionPhase.Windup:
                    return CombatActionPhase.Draw;
                case CombatActionPhase.Active:
                    return CombatActionPhase.Release;
                default:
                    return phase;
            }
        }
    }
}
