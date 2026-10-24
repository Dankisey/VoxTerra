using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.Net.Input;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    [Game, Replicated]
    public sealed class BodyHitboxComponent : IComponent
    {
        public BodyHitbox Value;
    }

    [Game, Replicated]
    public sealed class EquippedWeaponIdComponent : IComponent
    {
        public ushort Value;
    }

    [Game, Replicated]
    public sealed class CombatActionStateComponent : IComponent
    {
        public CombatActionState Value;
    }

    [Game]
    public sealed class CombatActionTargetComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class ActionHitRecordComponent : IComponent
    {
        public uint SourceNetworkId;
        public uint ActionInstanceId;
        public byte InstructionIndex;
        public uint TargetNetworkId;
    }

    [Game]
    public sealed class ActionEventMemoryComponent : IComponent
    {
        public ActionEventMemory Value;
    }

    [Game]
    public sealed class CombatInputBufferComponent : IComponent
    {
        public uint ExpiresAtTick;
        public PlayerInputButtons Buttons;
        public float LockedYaw;
    }
}
