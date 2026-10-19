using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    /// <summary>Собранное на персонаже оружие: объекты кусков и их переключение «в руке» ↔ «убрано».</summary>
    /// <remarks>
    /// Переключение — перевешивание куска на другую кость, а не второй комплект объектов. Состояние
    /// запоминается только чтобы не трогать трансформы каждый кадр: истину ведёт симуляция.
    /// </remarks>
    public sealed class WeaponAssembly
    {
        private static readonly Func<WeaponVisualPiece, bool> IsTwoHanded = piece => piece.IsTwoHanded;
        private static readonly Func<WeaponVisualPiece, bool> IsPosed = piece => piece.IsPosed;
        private static readonly Func<WeaponVisualPiece, bool> HasGuard = piece => piece.HasGuard;
        private static readonly Func<WeaponVisualPiece, bool> HasCalmHand = piece => piece.HasCalmHand;

        private readonly CombatantRenderParts _renderParts;
        private readonly CreatureRigView _view;
        private readonly List<WeaponPieceObject> _pieces;
        private readonly bool _isStowedInGuard;
        private readonly BowStringVisual _bowString;

        private bool _isTwoHandedInGuard;
        private float _guardStanceDegrees;
        private bool _isDrawn;
        private bool _isStowed;
        private CombatActionPhase _phase;
        private bool _hasApplied;

        public WeaponAssembly(
            CreatureRigView view,
            List<WeaponPieceObject> pieces,
            Material material,
            bool stowsInGuard = false,
            CombatantRenderParts renderParts = null
        )
        {
            _view = view;
            _renderParts = renderParts ?? new CombatantRenderParts();
            _pieces = pieces;
            _isStowedInGuard = stowsInGuard;
            foreach (WeaponPieceObject piece in pieces)
            {
                if (piece.Renderer != null)
                    _renderParts.Add(piece.Renderer, RenderPartKind.Weapon);
            }

            _bowString = BowStringVisual.Create(pieces, material, _renderParts);
        }

        public bool IsDrawn => _isDrawn;

        public bool IsStowedInGuard => _isStowedInGuard;

        public bool IsStowed => _isStowed;

        /// <summary>Держит ли вторая кисть оружие и в стойке, а не только в двуручном ударе.</summary>
        public bool IsTwoHandedInGuard => _isTwoHandedInGuard;

        /// <summary>Поворот тела к стороне оружия в стойке, градусы; плюс — вправо.</summary>
        public float GuardStanceDegrees => _guardStanceDegrees;

        public CombatActionPhase Phase => _phase;

        public WeaponAssembly WithGuard(bool isTwoHanded, float stanceDegrees)
        {
            _isTwoHandedInGuard = isTwoHanded;
            _guardStanceDegrees = stanceDegrees;

            return this;
        }

        /// <remarks>
        /// «Вооружён» решает стойку, хват и чью кость ведёт удар, «в ножнах» — куда повешен клинок: замах первого
        /// удара идёт при клинке в ножнах, и общий флаг гасил бы позу удара. Фаза нужна кускам, живущим не всё
        /// время, — стреле на тетиве.
        /// </remarks>
        public void SetState(bool isDrawn, bool isStowed, CombatActionPhase phase)
        {
            bool isSameState = _hasApplied && _isDrawn == isDrawn && _isStowed == isStowed && _phase == phase;

            if (isSameState)
                return;

            _isDrawn = isDrawn;
            _isStowed = isStowed;
            _phase = phase;
            _hasApplied = true;

            bool isInHand = isDrawn && isStowed == false;

            foreach (WeaponPieceObject piece in _pieces)
                Place(piece, isInHand, phase);

            bool keepsString = isInHand
                && (phase == CombatActionPhase.Draw || phase == CombatActionPhase.Hold || phase == CombatActionPhase.Release);

            if (keepsString == false)
                _bowString?.Reset();
        }

        /// <summary>Сводит тянущую кисть, середину тетивы и хвост стрелы в одну мировую точку.</summary>
        public void ApplyBowPose(Vector3 stringHandPosition, Vector3 aimDirection)
        {
            _bowString?.Apply(stringHandPosition, aimDirection);
        }

        public void ResetBowPose()
        {
            _bowString?.Reset();
        }

        public void ReleaseBowString(float share)
        {
            _bowString?.Release(share);
        }

        /// <remarks>
        /// Считается по трансформу куска: рукоять идёт вниз по его собственной оси Y, а кость про это
        /// не знает. У убранного оружия хвата нет — держать рукоять за спиной незачем.
        /// </remarks>
        public bool TryGetOffHandGrip(out WeaponGrip grip)
        {
            grip = default;
            bool isInHand = _isDrawn && _isStowed == false;

            if (isInHand == false || TryFindShownPiece(IsTwoHanded, out WeaponPieceObject piece) == false)
                return false;

            Transform pieceTransform = piece.Instance.transform;
            Vector3 gripPoint = pieceTransform.TransformPoint(new Vector3(0f, -piece.Piece.OffHandGripDistance, 0f));
            CreatureBone offHand = OppositeHandOf(piece.Piece.Held.Bone);

            grip = new WeaponGrip(gripPoint, pieceTransform.rotation, offHand);

            return true;
        }

        /// <remarks>Поза задаёт направление оружия, а повернуть надо кисть — без доворота одно из другого не получить.</remarks>
        public bool TryGetHeldPiece(out CreatureBone bone, out Quaternion placementRotation)
        {
            bone = CreatureBone.RightHand;
            placementRotation = Quaternion.identity;

            if (_isDrawn == false || TryFindShownPiece(IsPosed, out WeaponPieceObject piece) == false)
                return false;

            WeaponVisualPlacement placement = piece.Piece.Held;
            bone = placement.Bone;
            placementRotation = Quaternion.Euler(placement.Rotation);

            return true;
        }

        /// <summary>Висит ли кусок с позой сейчас на кисти — в руке или убранный в неё, как дубина существа без ножен.</summary>
        public bool TryGetPosedPieceOnHand(out CreatureBone bone, out Quaternion placementRotation)
        {
            bone = CreatureBone.RightHand;
            placementRotation = Quaternion.identity;

            if (TryFindShownPiece(IsPosed, out WeaponPieceObject piece) == false)
                return false;

            bool isInHand = _isDrawn && _isStowed == false;
            WeaponVisualPlacement placement = piece.Piece.PlacementOf(isInHand);
            bool isOnHand = placement.Bone == CreatureBone.LeftHand || placement.Bone == CreatureBone.RightHand;

            if (isOnHand == false)
                return false;

            bone = placement.Bone;
            placementRotation = Quaternion.Euler(placement.Rotation);

            return true;
        }

        /// <param name="preferStowed">
        /// Считать стойкой хват убранного оружия, даже если клинок ещё в руке: кисть едет сразу
        /// к ножнам, а не через центр тела. Только у оружия, которое в стойке убрано: остальное в стойке в руке.
        /// </param>
        /// <param name="localPosition">В осях персонажа от ступней, в обычном росте.</param>
        public bool TryGetGuard(bool preferStowed, out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            if (_isDrawn == false)
                return TryGetCalmGrip(out localPosition, out holdingBone);

            bool wantsStowedGrip = _isStowed || (preferStowed && _isStowedInGuard);

            if (wantsStowedGrip && TryGetStowedGrip(out localPosition, out holdingBone))
                return true;

            if (TryFindShownPiece(HasGuard, out WeaponPieceObject piece) == false)
                return false;

            localPosition = piece.Piece.GuardHandLocalPosition;
            holdingBone = piece.Piece.Held.Bone;

            return true;
        }

        /// <remarks>Убранное оружие без ножен остаётся в кисти, и кисть держит его в своей точке, как дубину на плече.</remarks>
        private bool TryGetCalmGrip(out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            if (TryFindShownPiece(HasCalmHand, out WeaponPieceObject piece) == false)
                return false;

            localPosition = piece.Piece.CalmHandLocalPosition;
            holdingBone = piece.Piece.Holstered.Bone;

            return true;
        }

        public bool TryGetOffHandRest(out Vector3 localPosition, out CreatureBone offHandBone)
        {
            localPosition = Vector3.zero;
            offHandBone = CreatureBone.LeftHand;

            if (_isDrawn == false)
                return false;

            foreach (WeaponPieceObject piece in _pieces)
            {
                bool hasRest = piece.Piece.HasOffHandRest && piece.Instance != null;

                if (hasRest == false)
                    continue;

                localPosition = piece.Piece.OffHandRestLocalPosition;
                offHandBone = OppositeHandOf(piece.Piece.Held.Bone);

                return true;
            }

            return false;
        }

        public void Destroy()
        {
            _bowString?.RemoveParts();

            foreach (WeaponPieceObject piece in _pieces)
            {
                _renderParts.Remove(piece.Renderer);

                if (piece.Instance != null)
                    Object.Destroy(piece.Instance);
            }

            _pieces.Clear();
        }

        /// <remarks>
        /// По трансформу самого клинка, а не числом в каталоге: начало модели и есть точка хвата,
        /// и в ножнах она уже стоит где надо. Делится на масштаб арматуры: стойка задаётся в обычном росте,
        /// и поза умножит её на него сама.
        /// </remarks>
        private bool TryGetStowedGrip(out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            if (TryFindShownPiece(IsTwoHanded, out WeaponPieceObject piece) == false)
                return false;

            localPosition = _view.transform.InverseTransformPoint(piece.Instance.transform.position) / _view.ArmatureScale;
            holdingBone = piece.Piece.Held.Bone;

            return true;
        }

        private bool TryFindShownPiece(Func<WeaponVisualPiece, bool> isWanted, out WeaponPieceObject found)
        {
            foreach (WeaponPieceObject piece in _pieces)
            {
                if (isWanted(piece.Piece) && piece.IsShown)
                {
                    found = piece;

                    return true;
                }
            }

            found = default;

            return false;
        }

        /// <remarks>Вычисляется, а не задаётся в каталоге: второе поле для того же разошлось бы с первым.</remarks>
        private static CreatureBone OppositeHandOf(CreatureBone holdingBone)
        {
            return holdingBone == CreatureBone.LeftHand ? CreatureBone.RightHand : CreatureBone.LeftHand;
        }

        private void Place(WeaponPieceObject piece, bool isInHand, CombatActionPhase phase)
        {
            if (piece.Instance == null)
                return;

            WeaponVisualPlacement placement = piece.Piece.PlacementOf(isInHand);
            bool isVisible = placement.IsVisible && piece.Piece.IsVisibleIn(phase);

            piece.Instance.SetActive(isVisible);

            if (isVisible == false)
                return;

            Transform bone = _view.BoneOf(placement.Bone);

            if (bone == null)
                return;

            if (piece.Renderer != null)
                _renderParts.ChangeBone(piece.Renderer, placement.Bone);

            if (piece.Piece.IsPosed)
                _bowString?.ChangeBone(placement.Bone);

            BonePlacement.Apply(
                piece.Instance.transform,
                bone,
                _view.RestRotationOf(placement.Bone),
                placement.Offset,
                placement.Rotation
            );
        }
    }
}
