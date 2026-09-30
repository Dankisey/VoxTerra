using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Одно срабатывание инструкции: кто действует, каким действием, какой инструкцией и в какой тик.</summary>
    /// <remarks>
    /// Команда берётся та, что лежит в сущности на этом шаге: из неё прицел, камера и точка под
    /// перекрестием. У сущности без команды (будущий моб) она пустая — прицел тогда выходит из глаз.
    /// </remarks>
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

        /// <summary>Кого исполнитель назвал целью на старте; ноль — действию цель не нужна.</summary>
        /// <remarks>Компонент цели кладёт шаг владельца; пока он ни разу не писал, цели нет.</remarks>
        public uint ClaimedTargetNetworkId => Source.hasCombatActionTarget ? Source.combatActionTarget.Value : NO_TARGET;

        /// <summary>Повторяется ли инструкция каждый тик фазы — тогда каждую цель она берёт один раз.</summary>
        public bool IsRepeating => Instruction.Trigger is WholePhaseActionTriggerData;

        public static ActionFiring Of(GameEntity source, CombatActionDefinition definition, int instructionIndex, uint tick)
        {
            return new ActionFiring(source, definition, instructionIndex, tick);
        }
    }
}
