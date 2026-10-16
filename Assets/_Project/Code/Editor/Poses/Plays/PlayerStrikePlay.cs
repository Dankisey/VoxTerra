using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net.Bridges;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Удар оружия или способность игрока: замах, активная, отход и фиксация по тикам из боевого каталога.</summary>
    public sealed class PlayerStrikePlay : PlayerTrackPlay
    {
        private readonly CombatActionId _kind;
        private readonly byte _index;

        /// <param name="index">Номер удара в связке или слот способности.</param>
        public PlayerStrikePlay(
            string label,
            CombatCatalog combat,
            ushort weaponId,
            AbilitySlots abilities,
            CombatActionId kind,
            byte index
        ) : base(label, weaponId, abilities)
        {
            _kind = kind;
            _index = index;
            HasWeaponPose = kind == CombatActionId.Katana;

            VisibleCombatAction probe = new VisibleCombatAction((ushort)kind, index, 0u, 0u, false);

            if (VisibleActionDefinitionFinder.TryFind(combat, weaponId, abilities, probe, out CombatActionDefinition definition) == false)
                return;

            AddPhase(CombatActionPhase.Windup, definition.WindupTicks);
            AddPhase(CombatActionPhase.Active, definition.ActiveTicks);
            AddPhase(CombatActionPhase.Recovery, definition.RecoveryTicks);
            AddPhase(CombatActionPhase.Finish, definition.FinishTicks);
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref HumanoidPoseInput input)
        {
            WriteAction((ushort)_kind, _index, phase, startTick, ref input.Action);
        }
    }
}
