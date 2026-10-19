using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    /// <summary>Оружие и планер гуманоида: экземпляры, хваты и состояние показа.</summary>
    /// <remarks>Меши и материалы принадлежат каталогам; освобождаются только собранные объекты.</remarks>
    public sealed class CharacterEquipment
    {
        private const float NO_WEIGHT = 0f;

        private readonly CombatantRenderParts _renderParts;
        private readonly CreatureRigView _rig;
        private readonly WeaponAssembler _weaponAssembler;
        private readonly GliderWingAssembler _gliderAssembler;
        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly CharacterAnimationSettings _settings;
        private readonly ActionPoseSampler _actions;

        private WeaponAssembly _weapon;
        private GliderWing _gliderWing;
        private GliderModel _appliedGliderModel;
        private ushort _appliedWeaponId;
        private bool _hasAppliedWeapon;

        public CharacterEquipment(
            CreatureRigView rig,
            WeaponAssembler weaponAssembler,
            GliderWingAssembler gliderAssembler,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            CharacterAnimationSettings settings,
            ActionPoseSampler actions,
            CombatantRenderParts renderParts
        )
        {
            _rig = rig;
            _renderParts = renderParts;
            _weaponAssembler = weaponAssembler;
            _gliderAssembler = gliderAssembler;
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
            _settings = settings;
            _actions = actions;
        }

        public CombatantRenderParts RenderParts => _renderParts;

        /// <summary>Держит ли кисть оружие прямо сейчас, а не просто «персонаж вооружён».</summary>
        /// <remarks>Катана в бою «взята», но на телесной способности лежит в ножнах: пустую кисть по клинку не доворачивать.</remarks>
        public bool IsHoldingWeapon => _weapon != null && _weapon.IsDrawn && _weapon.IsStowed == false;

        /// <summary>Держит ли идущая способность оружие в ведущей кисти — как парирование, которое вынимает клинок.</summary>
        /// <remarks>Ножны спрашиваются отдельно: лук в руке всегда, и иначе любая способность лучника уехала бы в кисть с луком.</remarks>
        private bool IsAbilityArmed => _weapon != null && _weapon.IsStowedInGuard && IsHoldingWeapon;

        /// <summary>Телесное ли действие идёт: у него ведущая кисть всегда правая — позы нарисованы для неё.</summary>
        public bool IsBodyAction(in HumanoidActionInput action)
        {
            return action.HasVisibleAction
                && action.VisibleAction.ActionId == (ushort)CombatActionId.Ability
                && IsAbilityArmed == false;
        }

        public bool TryGetOffHandGrip(out WeaponGrip grip)
        {
            grip = default(WeaponGrip);

            return _weapon != null && _weapon.TryGetOffHandGrip(out grip);
        }

        public bool TryGetOffHandRest(out Vector3 localPosition, out CreatureBone offHandBone)
        {
            localPosition = Vector3.zero;
            offHandBone = CreatureBone.LeftHand;

            return _weapon != null && _weapon.TryGetOffHandRest(out localPosition, out offHandBone);
        }

        public bool TryGetHeldPiece(out CreatureBone bone, out Quaternion placementRotation)
        {
            bone = CreatureBone.RightHand;
            placementRotation = Quaternion.identity;

            return _weapon != null && _weapon.TryGetHeldPiece(out bone, out placementRotation);
        }

        public bool TryGetPosedPieceOnHand(out CreatureBone bone, out Quaternion placementRotation)
        {
            bone = CreatureBone.RightHand;
            placementRotation = Quaternion.identity;

            return _weapon != null && _weapon.TryGetPosedPieceOnHand(out bone, out placementRotation);
        }

        /// <remarks>
        /// На возврате из финальной позы стойкой считается хват убранного оружия: иначе кисть едет
        /// через центр тела, и клинок мелькает посреди него.
        /// </remarks>
        public bool TryGetGuard(out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            return _weapon != null && _weapon.TryGetGuard(_actions.Strike.IsReleasing, out localPosition, out holdingBone);
        }

        /// <summary>На сколько тело стоит повёрнутым к стороне оружия, пока оно в руке, — и в стойке, и в ударе.</summary>
        /// <remarks>Удары с таким оружием авторятся от повёрнутой стойки: иначе тело разворачивалось бы на каждом замахе.</remarks>
        public float GuardStanceDegreesOf()
        {
            return IsHoldingWeapon ? _weapon.GuardStanceDegrees : 0f;
        }

        public bool IsTwoHandedGrip(in HumanoidActionInput action)
        {
            if (_weapon == null || _weapon.IsStowed)
                return false;

            // Действия нет — клинок уже в ножнах, и вторая кисть лежит на них; копьё наготове держат двумя руками.
            if (action.HasVisibleAction == false)
                return _weapon.IsTwoHandedInGuard;

            if (TryFindStrike(action, out StrikeAnimation strike) == false)
                return true;

            // Кисть сходит с рукояти ровно тогда, когда клинок поехал в ножны: отпущенный раньше хват выглядит
            // брошенным, а по одной фазе кисть прыгает с ножен на рукоять и обратно.
            return strike.IsTwoHandedIn(action.VisiblePhase) && IsCarryingToSheath(action, strike) == false;
        }

        /// <summary>Поза удара видимого действия: из неё хват берёт, как вторая кисть идёт к рукояти.</summary>
        public bool TryGetStrikePose(in HumanoidActionInput action, out StrikeAnimation strike)
        {
            strike = null;

            return action.HasVisibleAction && TryFindStrike(action, out strike);
        }

        public void ApplyBowPose(Vector3 stringHandPosition, Vector3 aimDirection)
        {
            _weapon?.ApplyBowPose(stringHandPosition, aimDirection);
        }

        public void ResetBowPose()
        {
            _weapon?.ResetBowPose();
        }

        public void ReleaseBowString(float share)
        {
            _weapon?.ReleaseBowString(share);
        }

        /// <summary>Собирает оружие по номеру и ставит его состояние: освобождает руки слоям и возвращает перед атакой.</summary>
        /// <remarks>Пересборка — на смену номера; состояние ставится каждый кадр, повторы отсекает сама сборка.</remarks>
        public void RefreshWeapon(in HumanoidActionInput action, bool isArmed)
        {
            ushort weaponId = action.EquippedWeaponId;
            bool isWeaponChanged = _hasAppliedWeapon == false || weaponId != _appliedWeaponId;

            if (isWeaponChanged)
            {
                DestroyWeapon();

                _appliedWeaponId = weaponId;
                _hasAppliedWeapon = true;
                _weapon = _weaponAssembler.Assemble(_rig, weaponId, _renderParts);
            }

            if (_weapon == null)
                return;

            bool isStowed = isArmed && IsBladeStowed(action);

            _weapon.SetState(isArmed, isStowed, action.VisiblePhase);
        }

        /// <remarks>Зовётся после постановки позы: крыло и кисти берутся из одной её точки.</remarks>
        public void RefreshGliderWing(CharacterGlidePose glide)
        {
            float weight = glide.Weight;
            GliderModel model = _settings.Body.GlidePose.Model;

            if (model != _appliedGliderModel)
            {
                _gliderWing?.Destroy();
                _gliderWing = null;
                _appliedGliderModel = model;
            }

            if (weight <= NO_WEIGHT)
            {
                _gliderWing?.Hide();

                return;
            }

            _gliderWing ??= _gliderAssembler?.Assemble(_rig.transform, _renderParts);
            _gliderWing?.Place(glide.WingPosition, glide.WingRotation, weight, glide.ModelScale);
        }

        public void DestroyWeapon()
        {
            _hasAppliedWeapon = false;

            if (_weapon == null)
                return;

            _weapon.Destroy();
            _weapon = null;
        }

        public void Destroy()
        {
            DestroyWeapon();
            _gliderWing?.Destroy();
            _gliderWing = null;
            _appliedGliderModel = null;
        }

        /// <remarks>
        /// Выводится из текущего действия без истории, поэтому зритель видит то же, что владелец, без сетевого поля.
        /// Защёлка «вынул и держит» оставила бы стойку после первого удара с обнажённым клинком.
        /// </remarks>
        private bool IsBladeStowed(in HumanoidActionInput action)
        {
            bool stowsInGuard = _weapon != null && _weapon.IsStowedInGuard;
            StrikeAnimation strike = null;
            bool hasStrike = action.HasVisibleAction && TryFindStrike(action, out strike);

            // В стойке — как велит каталог моделей: катана в ножнах, у лука ножен нет.
            if (hasStrike == false)
                return stowsInGuard;

            // У способности флаг читается наоборот: связки нет, и «не вынимает» значит «остаётся в ножнах».
            // Парирование вынимает клинок само и держит его всё действие.
            if (action.VisibleAction.ActionId == (ushort)CombatActionId.Ability)
                return stowsInGuard && strike.DrawsFromSheath == false;

            return stowsInGuard
                && strike.DrawsFromSheath
                && action.VisiblePhase == CombatActionPhase.Windup;
        }

        /// <summary>Идёт ли сейчас перенос клинка в ножны — последняя доля фиксации, по тому же числу, что ведёт дугу.</summary>
        private bool IsCarryingToSheath(in HumanoidActionInput action, StrikeAnimation strike)
        {
            StrikePlayback playback = _actions.Strike;
            int finishPhase = ActionMotionFinder.StrikeTrackPhaseOf(CombatActionPhase.Finish);
            PoseTrackPhase finish = null;
            bool hasFinish = strike.HasMotion && strike.Track.TryGetPhase(finishPhase, out finish);

            return strike.SheathesOnFinish
                && hasFinish
                && action.VisiblePhase == CombatActionPhase.Finish
                && playback.IsActive
                && playback.Progress >= finish.HoldShare;
        }

        private bool TryFindStrike(in HumanoidActionInput action, out StrikeAnimation strike)
        {
            bool isCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;

            if (isCreatureAttack)
                return ActionMotionFinder.TryFindCreatureStrike(_combatCatalog, _presentationCatalog, action.State.DefinitionId, out _, out strike);

            return ActionMotionFinder.TryFindStrike(
                _combatCatalog,
                _presentationCatalog,
                action.EquippedWeaponId,
                action.Abilities,
                action.VisibleAction,
                out strike
            );
        }
    }
}
