using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <remarks>У сущности без команды (моба) команда пустая — прицел тогда выходит из глаз.</remarks>
    public readonly struct ActionFiring
    {
        private const uint NO_TARGET = 0u;

        public readonly GameEntity Source;
        public readonly CombatActionState Action;
        public readonly CombatActionDefinition Definition;
        public readonly ActionInstructionData Instruction;
        public readonly byte InstructionIndex;

        /// <summary>Тик срабатывания: им называется всё, что инструкция выпустила.</summary>
        public readonly uint Tick;

        public readonly InputCommand Command;

        private ActionFiring(
            GameEntity source,
            CombatActionDefinition definition,
            int instructionIndex,
            uint tick
        )
        {
            Source = source;
            Action = source.combatActionState.Value;
            Definition = definition;
            Instruction = definition.Instructions[instructionIndex];
            InstructionIndex = (byte)instructionIndex;
            Tick = tick;
            Command = source.hasInput ? source.input.Value : default(InputCommand);
        }

        public uint SourceNetworkId => Source.networkId.Value;
        public float3 SourceFeet => Source.position.Value;

        public uint ClaimedTargetNetworkId => Source.hasCombatActionTarget ? Source.combatActionTarget.Value : NO_TARGET;

        public bool IsRepeating => ActionTriggerClock.IsRepeating(Instruction.Trigger);

        public static ActionFiring Of(GameEntity source, CombatActionDefinition definition, int instructionIndex, uint tick)
        {
            return new ActionFiring(source, definition, instructionIndex, tick);
        }
    }
}
