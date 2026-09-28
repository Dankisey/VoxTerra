using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Собранное на персонаже оружие: объекты кусков и их переключение «в руке» ↔ «убрано».</summary>
    /// <remarks>
    /// Переключение — перевешивание куска на другую кость, а не второй комплект объектов. Состояние
    /// запоминается только чтобы не трогать трансформы каждый кадр: истину ведёт симуляция.
    /// </remarks>
    public sealed class WeaponAssembly
    {
        private static readonly int GhostId = Shader.PropertyToID("_Ghost");

        private static readonly Func<WeaponVisualPiece, bool> IsTwoHanded = piece => piece.IsTwoHanded;
        private static readonly Func<WeaponVisualPiece, bool> IsPosed = piece => piece.IsPosed;
        private static readonly Func<WeaponVisualPiece, bool> HasGuard = piece => piece.HasGuard;

        private readonly CharacterRigView _view;
        private readonly List<WeaponPieceObject> _pieces;
        private readonly bool _stowsInGuard;
        private readonly BowStringVisual _bowString;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        private bool _isDrawn;
        private bool _isStowed;
        private CombatActionPhase _phase;
        private bool _hasApplied;
        private float _ghost;

        public WeaponAssembly(
            CharacterRigView view,
            List<WeaponPieceObject> pieces,
            Material material,
            bool stowsInGuard = false
        )
        {
            _view = view;
            _pieces = pieces;
            _stowsInGuard = stowsInGuard;
            _bowString = BowStringVisual.Create(pieces, material);
        }

        /// <summary>Вооружён ли персонаж в том виде, в котором его последний раз поставили.</summary>
        public bool IsDrawn => _isDrawn;

        /// <summary>Остаётся ли это оружие убранным, пока персонаж просто стоит в стойке.</summary>
        public bool StowsInGuard => _stowsInGuard;

        /// <summary>Лежит ли клинок в ножнах, хотя персонаж уже держит рукоять.</summary>
        public bool IsStowed => _isStowed;

        public CombatActionPhase Phase => _phase;

        /// <summary>Делает оружие таким же призрачным, как хозяин: куски — отдельные объекты от тела.</summary>
        public void SetGhost(float weight)
        {
            float value = Mathf.Clamp01(weight);

            if (Mathf.Approximately(value, _ghost))
                return;

            _ghost = value;

            foreach (WeaponPieceObject piece in _pieces)
            {
                if (piece.Instance == null)
                    continue;

                MeshRenderer renderer = piece.Instance.GetComponent<MeshRenderer>();

                if (renderer == null)
                    continue;

                renderer.GetPropertyBlock(_properties);
                _properties.SetFloat(GhostId, value);
                renderer.SetPropertyBlock(_properties);
            }
        }

        /// <summary>Ставит куски по состоянию оружия и фазе действия. Повтор того же состояния ничего не делает.</summary>
        /// <remarks>
        /// «Вооружён» и «в ножнах» — разные состояния: первое решает стойку, хват и чью кость ведёт удар,
        /// второе — куда повешен клинок. Замах первого удара идёт при клинке в ножнах, и общий флаг
        /// гасил бы саму позу удара. Фаза нужна кускам, живущим не всё время, — стреле на тетиве.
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

            _bowString?.Reset();
        }

        /// <summary>Сводит тянущую кисть, середину тетивы и хвост стрелы в одну мировую точку.</summary>
        public void ApplyBowPose(Vector3 stringHandPosition, Vector3 aimDirection)
        {
            _bowString?.Apply(stringHandPosition, aimDirection);
        }

        /// <summary>Возвращает тетиву в прямое положение после выхода из позы натяжения.</summary>
        public void ResetBowPose()
        {
            _bowString?.Reset();
        }

        /// <summary>Мировая точка хвата второй руки и поворот самого оружия.</summary>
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

        /// <summary>Кость, которая держит ведомый позой кусок, и его постоянный доворот на ней.</summary>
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

        /// <summary>Точка боевой стойки вынутого оружия и кость, которая его держит.</summary>
        /// <param name="preferStowed">
        /// Считать стойкой хват убранного оружия, даже если клинок ещё в руке: кисть едет сразу
        /// к ножнам, а не через центр тела.
        /// </param>
        public bool TryGetGuard(bool preferStowed, out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            if (_isDrawn == false)
                return false;

            bool wantsStowedGrip = _isStowed || preferStowed;

            if (wantsStowedGrip && TryGetStowedGrip(out localPosition, out holdingBone))
                return true;

            if (TryFindShownPiece(HasGuard, out WeaponPieceObject piece) == false)
                return false;

            localPosition = piece.Piece.GuardHandLocalPosition;
            holdingBone = piece.Piece.Held.Bone;

            return true;
        }

        /// <summary>Точка покоя свободной кисти в осях персонажа: у катаны это ножны.</summary>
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

        /// <summary>Убирает все созданные объекты: при смене оружия и при уходе персонажа.</summary>
        public void Destroy()
        {
            foreach (WeaponPieceObject piece in _pieces)
            {
                if (piece.Instance != null)
                    Object.Destroy(piece.Instance);
            }

            _pieces.Clear();
        }

        /// <remarks>
        /// По трансформу самого клинка, а не числом в каталоге: начало модели и есть точка хвата,
        /// и в ножнах она уже стоит где надо.
        /// </remarks>
        private bool TryGetStowedGrip(out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            if (TryFindShownPiece(IsTwoHanded, out WeaponPieceObject piece) == false)
                return false;

            localPosition = _view.transform.InverseTransformPoint(piece.Instance.transform.position);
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
