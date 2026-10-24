using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    public sealed class CharacterActionPresentation
    {
        private readonly PlayerPresentationReader _reader;
        private readonly Transform _root;
        private readonly CombatCatalog _combatCatalog;
        private readonly HumanoidPose _pose;

        private bool _hasAppliedDamageFlash;
        private readonly BowAim _bowAim;
        private readonly VisibleActionDefinitionFinder _visibleActionDefinitionFinder;

        public CharacterActionPresentation(PlayerPresentationReader reader, Transform root, CombatCatalog combatCatalog, HumanoidPose pose,
            BowAim bowAimDependency,
            VisibleActionDefinitionFinder visibleActionDefinitionFinderDependency
        )
        {
            _bowAim = bowAimDependency;
            _visibleActionDefinitionFinder = visibleActionDefinitionFinderDependency;
            _reader = reader;
            _root = root;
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

            bool hasAction = _reader != null && _reader.TryGetVisibleAction(out action);

            return hasAction && _visibleActionDefinitionFinder.TryFind(
                _combatCatalog,
                _reader.EquippedWeaponId,
                _reader.Abilities,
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

            return _bowAim.TryGetShotPoint(world, combatContent.Aim, bow.Shot, action.State, (float3)_root.position, AimCommand(), out point, out projectile);
        }

        public bool IsShootingBow()
        {
            return _reader.TryGetVisibleAction(out VisibleCombatAction action)
                && action.ActionId == (ushort)CombatActionId.Bow;
        }

        public HumanoidActionInput ReadActionInput(uint tick)
        {
            bool hasVisibleAction = _reader.TryGetVisibleAction(out VisibleCombatAction visibleAction);

            return new HumanoidActionInput
            {
                HasVisibleAction = hasVisibleAction,
                VisibleAction = visibleAction,
                State = _reader.ActionState,
                IsCombatMode = _reader.IsInCombatMode(tick),
                IsDodging = _reader.IsDodging(tick),
                DodgeYaw = _reader.DodgeYaw,
                EquippedWeaponId = _reader.EquippedWeaponId,
                Abilities = _reader.Abilities
            };
        }

        private InputCommand AimCommand()
        {
            if (_reader.TryGetFreshInput(out InputCommand input))
                return input;

            float2 look = _reader.Look;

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
