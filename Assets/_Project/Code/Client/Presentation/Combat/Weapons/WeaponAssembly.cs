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
    public sealed class WeaponAssembly
    {
        private readonly Func<WeaponVisualPiece, bool> _isTwoHanded;
        private readonly Func<WeaponVisualPiece, bool> _isPosed;
        private readonly Func<WeaponVisualPiece, bool> _hasGuard;
        private readonly Func<WeaponVisualPiece, bool> _hasCalmHand;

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
        private readonly BonePlacement _bonePlacement;
        private readonly BowStringVisualFactory _bowStringVisualFactory;

        public WeaponAssembly(
            CreatureRigView view,
            List<WeaponPieceObject> pieces,
            Material material,
            BonePlacement bonePlacementDependency,
            BowStringVisualFactory bowStringVisualFactoryDependency,
            bool stowsInGuard = false,
            CombatantRenderParts renderParts = null
        )
        {
            _bonePlacement = bonePlacementDependency;
            _bowStringVisualFactory = bowStringVisualFactoryDependency;
            _isTwoHanded = piece => piece.IsTwoHanded;
            _isPosed = piece => piece.IsPosed;
            _hasGuard = piece => piece.HasGuard;
            _hasCalmHand = piece => piece.HasCalmHand;
            _view = view;
            _renderParts = renderParts ?? new CombatantRenderParts();
            _pieces = pieces;
            _isStowedInGuard = stowsInGuard;
            foreach (WeaponPieceObject piece in pieces)
            {
                if (piece.Renderer != null)
                    _renderParts.Add(piece.Renderer, RenderPartKind.Weapon);
            }

            _bowString = _bowStringVisualFactory.Create(pieces, material, _renderParts);
        }

        public bool IsDrawn => _isDrawn;

        public bool IsStowedInGuard => _isStowedInGuard;

        public bool IsStowed => _isStowed;

        public bool IsTwoHandedInGuard => _isTwoHandedInGuard;

        public float GuardStanceDegrees => _guardStanceDegrees;

        public CombatActionPhase Phase => _phase;

        public WeaponAssembly WithGuard(bool isTwoHanded, float stanceDegrees)
        {
            _isTwoHandedInGuard = isTwoHanded;
            _guardStanceDegrees = stanceDegrees;

            return this;
        }

        // The first draw windup needs an armed pose while the blade is still sheathed.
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

        public bool TryGetOffHandGrip(out WeaponGrip grip)
        {
            grip = default;
            bool isInHand = _isDrawn && _isStowed == false;

            if (isInHand == false || TryFindShownPiece(_isTwoHanded, out WeaponPieceObject piece) == false)
                return false;

            Transform pieceTransform = piece.Instance.transform;
            Vector3 gripPoint = pieceTransform.TransformPoint(new Vector3(0f, -piece.Piece.OffHandGripDistance, 0f));
            CreatureBone offHand = OppositeHandOf(piece.Piece.Held.Bone);

            grip = new WeaponGrip(gripPoint, pieceTransform.rotation, offHand);

            return true;
        }

        public bool TryGetHeldPiece(out CreatureBone bone, out Quaternion placementRotation)
        {
            bone = CreatureBone.RightHand;
            placementRotation = Quaternion.identity;

            if (_isDrawn == false || TryFindShownPiece(_isPosed, out WeaponPieceObject piece) == false)
                return false;

            WeaponVisualPlacement placement = piece.Piece.Held;
            bone = placement.Bone;
            placementRotation = Quaternion.Euler(placement.Rotation);

            return true;
        }

        public bool TryGetPosedPieceOnHand(out CreatureBone bone, out Quaternion placementRotation)
        {
            bone = CreatureBone.RightHand;
            placementRotation = Quaternion.identity;

            if (TryFindShownPiece(_isPosed, out WeaponPieceObject piece) == false)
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

        public bool TryGetGuard(bool preferStowed, out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            if (_isDrawn == false)
                return TryGetCalmGrip(out localPosition, out holdingBone);

            bool wantsStowedGrip = _isStowed || (preferStowed && _isStowedInGuard);

            if (wantsStowedGrip && TryGetStowedGrip(out localPosition, out holdingBone))
                return true;

            if (TryFindShownPiece(_hasGuard, out WeaponPieceObject piece) == false)
                return false;

            localPosition = piece.Piece.GuardHandLocalPosition;
            holdingBone = piece.Piece.Held.Bone;

            return true;
        }

        private bool TryGetCalmGrip(out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            if (TryFindShownPiece(_hasCalmHand, out WeaponPieceObject piece) == false)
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

        // Remove rig scale here because pose placement applies it again.
        private bool TryGetStowedGrip(out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            if (TryFindShownPiece(_isTwoHanded, out WeaponPieceObject piece) == false)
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

        private CreatureBone OppositeHandOf(CreatureBone holdingBone)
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
            _bonePlacement.Apply(
                piece.Instance.transform,
                bone,
                _view.RestRotationOf(placement.Bone),
                placement.Offset,
                placement.Rotation
            );
        }
    }
}
