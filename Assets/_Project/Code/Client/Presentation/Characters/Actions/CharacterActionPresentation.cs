using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    /// <summary>Вход действия игрока для общей позы и вспышка его частей.</summary>
    public sealed class CharacterActionPresentation
    {
        private readonly PlayerNetworkBridge _bridge;
        private readonly CombatCatalog _combatCatalog;
        private readonly HumanoidPose _pose;

        private bool _hasAppliedDamageFlash;

        public CharacterActionPresentation(PlayerNetworkBridge bridge, CombatCatalog combatCatalog, HumanoidPose pose)
        {
            _bridge = bridge;
            _combatCatalog = combatCatalog;
            _pose = pose;
        }

        public HumanoidPose Pose => _pose;

        public void Refresh(uint tick, CharacterAppearanceBinding appearance, float now)
        {
            _pose.RefreshWeapon(ReadActionInput(tick));
            ApplyDamageFlash(appearance, now);
        }

        public void Destroy()
        {
            _pose.Equipment.Destroy();
            _hasAppliedDamageFlash = false;
        }

        public bool TryGetVisibleActionDefinition(out VisibleCombatAction action, out CombatActionDefinition definition)
        {
            action = default(VisibleCombatAction);
            definition = null;

            bool hasAction = _bridge != null && _bridge.TryGetVisibleAction(out action);

            return hasAction && VisibleActionDefinitionFinder.TryFind(
                _combatCatalog,
                _bridge.EquippedWeaponId,
                _bridge.Abilities,
                action,
                out definition
            );
        }

        public bool TryReadBowAim(
            IWorld world,
            CombatContentState combatContent,
            in HumanoidActionInput action,
            out float3 point,
            out ProjectileDefinition projectile
        )
        {
            point = float3.zero;
            projectile = null;

            bool isShooting = action.State.ActionId == (ushort)CombatActionId.Bow;
            BowWeaponDefinition bow = isShooting ? _combatCatalog.Definitions.BowWeaponById(action.EquippedWeaponId) : null;

            if (combatContent.IsValidated == false || bow == null)
                return false;

            return BowAim.TryGetShotPoint(world, combatContent.Aim, bow.Shot, action.State, (float3)_bridge.transform.position, AimCommand(), out point, out projectile);
        }

        public bool IsShootingBow()
        {
            return _bridge.TryGetVisibleAction(out VisibleCombatAction action)
                && action.ActionId == (ushort)CombatActionId.Bow;
        }

        public HumanoidActionInput ReadActionInput(uint tick)
        {
            bool hasVisibleAction = _bridge.TryGetVisibleAction(out VisibleCombatAction visibleAction);

            return new HumanoidActionInput
            {
                HasVisibleAction = hasVisibleAction,
                VisibleAction = visibleAction,
                State = _bridge.ActionState,
                IsCombatMode = _bridge.IsInCombatMode(tick),
                IsDodging = _bridge.IsDodging(tick),
                DodgeYaw = _bridge.DodgeYaw,
                EquippedWeaponId = _bridge.EquippedWeaponId,
                Abilities = _bridge.Abilities
            };
        }

        /// <remarks>Зрителю команды не приезжают: точку под перекрестием заменяет луч взгляда по блокам.</remarks>
        private InputCommand AimCommand()
        {
            if (_bridge.TryGetFreshInput(out InputCommand input))
                return input;

            float2 look = _bridge.Look;

            return new InputCommand(0u, float2.zero, look.x, look.y, false);
        }

        private void ApplyDamageFlash(CharacterAppearanceBinding appearance, float now)
        {
            if (appearance.HasAssembly == false)
                return;

            CharacterHitReaction hitReaction = _pose.HitReaction;

            if (hitReaction.TryGetFlash(now, out float weight))
            {
                appearance.SetDamageFlash(hitReaction.FlashColor, weight);
                _hasAppliedDamageFlash = weight > 0f;

                return;
            }

            if (_hasAppliedDamageFlash == false)
                return;

            appearance.SetDamageFlash(hitReaction.FlashColor, 0f);
            _hasAppliedDamageFlash = false;
        }
    }
}
