using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>
    /// Собранное на персонаже оружие: созданные объекты кусков и переключение
    /// «в руке» ↔ «убрано».
    /// </summary>
    /// <remarks>
    /// Переключение — это перевешивание куска на другую кость, а не два комплекта объектов:
    /// комплектов было бы вдвое больше, а разницы на экране никакой. Состояние здесь
    /// запоминается только затем, чтобы не трогать трансформы каждый кадр; истину про
    /// «вынуто ли оружие» ведёт симуляция, а не этот класс.
    /// </remarks>
    public sealed class WeaponAssembly
    {
        private readonly CharacterRigView _view;
        private readonly List<WeaponPieceObject> _pieces;
        private readonly bool _stowsInGuard;

        private bool _isDrawn;
        private bool _isStowed;
        private CombatActionPhase _phase;
        private bool _hasApplied;

        public WeaponAssembly(CharacterRigView view, List<WeaponPieceObject> pieces, bool stowsInGuard = false)
        {
            _stowsInGuard = stowsInGuard;
            _view = view;
            _pieces = pieces;
        }

        /// <summary>Вооружён ли персонаж в том виде, в котором его последний раз поставили.</summary>
        public bool IsDrawn => _isDrawn;

        /// <summary>Остаётся ли это оружие убранным, пока персонаж просто стоит в стойке.</summary>
        public bool StowsInGuard => _stowsInGuard;

        /// <summary>Лежит ли клинок в ножнах, хотя персонаж уже держит рукоять.</summary>
        public bool IsStowed => _isStowed;

        /// <summary>Фаза действия, под которую куски расставлены сейчас.</summary>
        public CombatActionPhase Phase => _phase;

        /// <summary>
        /// Ставит куски по состоянию оружия и фазе действия. Повторный вызов с той же парой
        /// ничего не делает.
        /// </summary>
        /// <remarks>
        /// Фаза нужна потому, что часть кусков живёт не всё время: стрела лежит на тетиве,
        /// только пока лук натягивают. Класс при этом по-прежнему ничего не решает сам —
        /// и «вынуто ли оружие», и фазу ведёт симуляция.
        /// </remarks>
        public void SetState(bool isDrawn, CombatActionPhase phase)
        {
            SetState(isDrawn, false, phase);
        }

        /// <summary>
        /// То же, но с отдельным состоянием «клинок ещё в ножнах».
        /// </summary>
        /// <remarks>
        /// Состояний два, и это не одно и то же. «Вооружён» отвечает за то, что персонаж
        /// вообще взялся за оружие: от него зависят стойка руки, хват и то, чью кость ведёт
        /// удар. «В ножнах» отвечает только за то, куда повешена модель клинка. Один флаг
        /// на оба смысла не годится: замах первого удара идёт при клинке в ножнах, и общий
        /// флаг гасил бы в этот момент саму позу удара.
        /// </remarks>
        public void SetState(bool isDrawn, bool isStowed, CombatActionPhase phase)
        {
            if (_hasApplied && _isDrawn == isDrawn && _isStowed == isStowed && _phase == phase)
                return;

            _isDrawn = isDrawn;
            _isStowed = isStowed;
            _phase = phase;
            _hasApplied = true;

            for (int index = 0; index < _pieces.Count; index++)
                Apply(_pieces[index], isDrawn && isStowed == false, phase);
        }

        /// <summary>
        /// Отдаёт мировую точку, в которой лежит хват второй руки, и поворот самого оружия.
        /// </summary>
        /// <remarks>
        /// Считается по трансформу куска, а не по кости: оружие висит на кисти со своим
        /// смещением и поворотом, и рукоять идёт вниз по его собственной оси Y. Кость
        /// такого не знает.
        ///
        /// Возвращает <c>false</c> у одноручного оружия и у убранного: держать вторую руку
        /// на рукояти, лежащей за спиной, незачем.
        /// </remarks>
        public bool TryGetOffHandGrip(out WeaponGrip grip)
        {
            grip = default(WeaponGrip);

            if (_isDrawn == false || _isStowed)
                return false;

            for (int index = 0; index < _pieces.Count; index++)
            {
                WeaponPieceObject piece = _pieces[index];

                if (piece.Piece.IsTwoHanded == false || piece.Instance == null || piece.Instance.activeSelf == false)
                    continue;

                Transform transform = piece.Instance.transform;
                HumanBodyBones holdingBone = piece.Piece.PlacementOf(true).Bone;

                grip = new WeaponGrip(
                    transform.TransformPoint(new Vector3(0f, -piece.Piece.OffHandGripDistance, 0f)),
                    transform.rotation,
                    OppositeHandOf(holdingBone));

                return true;
            }

            return false;
        }

        /// <summary>Кость, которая держит оружие, и поворот куска относительно позы покоя.</summary>
        /// <remarks>
        /// Нужно процедурной позе: она задаёт, куда смотрит клинок или лук, а повернуть надо
        /// кисть. Оружие висит на кисти со своим постоянным доворотом, и без него из
        /// направления оружия не получить поворот кости.
        ///
        /// Кусок ищется по флагу «ведётся позой», а не по двуручности: лук одноручный,
        /// но позу ведёт именно он.
        /// </remarks>
        public bool TryGetHeldPiece(out HumanBodyBones bone, out Quaternion placementRotation)
        {
            bone = HumanBodyBones.RightHand;
            placementRotation = Quaternion.identity;

            if (_isDrawn == false)
                return false;

            for (int index = 0; index < _pieces.Count; index++)
            {
                WeaponPieceObject piece = _pieces[index];

                if (piece.Piece.IsPosed == false || piece.Instance == null || piece.Instance.activeSelf == false)
                    continue;

                WeaponVisualPlacement placement = piece.Piece.PlacementOf(true);

                bone = placement.Bone;
                placementRotation = Quaternion.Euler(placement.Rotation);

                return true;
            }

            return false;
        }

        /// <remarks>
        /// Свободная рука — противоположная той, на которой висит оружие. Считается здесь,
        /// а не задаётся в каталоге: второе поле для того же самого разошлось бы с первым.
        /// </remarks>
        private static HumanBodyBones OppositeHandOf(HumanBodyBones holdingBone)
        {
            return holdingBone == HumanBodyBones.LeftHand ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand;
        }

        /// <summary>Отдаёт точку боевой стойки вынутого оружия и кость, которая его держит.</summary>
        /// <remarks>
        /// Нужна процедурной стойке: без неё кисть с мечом парковалась там же, где пустая, —
        /// сбоку от тела, — и двуручный хват уводил вторую кисть туда же. Обе руки оказывались
        /// справа от корпуса, и от этой же точки разъезжались первые кадры всех клипов.
        /// </remarks>
        public bool TryGetGuard(out Vector3 localPosition, out HumanBodyBones holdingBone)
        {
            return TryGetGuard(false, out localPosition, out holdingBone);
        }

        /// <param name="preferStowed">
        /// Считать стойкой хват убранного оружия, даже если клинок ещё в руке. Так уходит
        /// из кадра возврат «через центр»: кисть едет сразу к ножнам, а клинок уезжает
        /// в них ровно там, где рука его и оставляет.
        /// </param>
        public bool TryGetGuard(bool preferStowed, out Vector3 localPosition, out HumanBodyBones holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = HumanBodyBones.RightHand;

            if (_isDrawn == false)
                return false;

            if ((_isStowed || preferStowed) && TryGetStowedGrip(out localPosition, out holdingBone))
                return true;

            for (int index = 0; index < _pieces.Count; index++)
            {
                WeaponPieceObject piece = _pieces[index];

                if (piece.Piece.HasGuard == false || piece.Instance == null || piece.Instance.activeSelf == false)
                    continue;

                localPosition = piece.Piece.GuardHandLocalPosition;
                holdingBone = piece.Piece.PlacementOf(true).Bone;

                return true;
            }

            return false;
        }

        /// <summary>
        /// Точка покоя свободной кисти в осях персонажа: у катаны это ножны.
        /// </summary>
        public bool TryGetOffHandRest(out Vector3 localPosition, out HumanBodyBones offHandBone)
        {
            localPosition = Vector3.zero;
            offHandBone = HumanBodyBones.LeftHand;

            if (_isDrawn == false)
                return false;

            for (int index = 0; index < _pieces.Count; index++)
            {
                WeaponPieceObject piece = _pieces[index];

                if (piece.Piece.HasOffHandRest == false || piece.Instance == null)
                    continue;

                localPosition = piece.Piece.OffHandRestLocalPosition;
                offHandBone = OppositeHandOf(piece.Piece.PlacementOf(true).Bone);

                return true;
            }

            return false;
        }

        /// <summary>
        /// Где лежит рукоять убранного клинка и какая кисть за неё берётся.
        /// </summary>
        /// <remarks>
        /// Считается по трансформу самого куска, а не отдельным числом в каталоге: начало
        /// модели клинка и есть точка хвата, и пока он лежит в ножнах, она уже стоит там,
        /// где надо. Второе число для того же самого разъехалось бы при первой правке
        /// размещения ножен.
        /// </remarks>
        private bool TryGetStowedGrip(out Vector3 localPosition, out HumanBodyBones holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = HumanBodyBones.RightHand;

            for (int index = 0; index < _pieces.Count; index++)
            {
                WeaponPieceObject piece = _pieces[index];

                if (piece.Piece.IsTwoHanded == false || piece.Instance == null || piece.Instance.activeSelf == false)
                    continue;

                localPosition = _view.transform.InverseTransformPoint(piece.Instance.transform.position);
                holdingBone = piece.Piece.PlacementOf(true).Bone;

                return true;
            }

            return false;
        }

        /// <summary>Убирает все созданные объекты. Зовётся при смене оружия и при уходе персонажа.</summary>
        public void Destroy()
        {
            for (int index = 0; index < _pieces.Count; index++)
            {
                if (_pieces[index].Instance != null)
                    Object.Destroy(_pieces[index].Instance);
            }

            _pieces.Clear();
        }

        private void Apply(WeaponPieceObject piece, bool isDrawn, CombatActionPhase phase)
        {
            WeaponVisualPlacement placement = piece.Piece.PlacementOf(isDrawn);

            if (piece.Instance == null)
                return;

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
                placement.Rotation);
        }
    }

    /// <summary>Куда свободной руке лечь на рукояти и какая рука свободна.</summary>
    public readonly struct WeaponGrip
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly HumanBodyBones OffHandBone;

        public WeaponGrip(Vector3 position, Quaternion rotation, HumanBodyBones offHandBone)
        {
            Position = position;
            Rotation = rotation;
            OffHandBone = offHandBone;
        }
    }

    /// <summary>Созданный объект одного куска оружия и запись каталога, по которой он сделан.</summary>
    public readonly struct WeaponPieceObject
    {
        public readonly GameObject Instance;
        public readonly WeaponVisualPiece Piece;

        public WeaponPieceObject(GameObject instance, WeaponVisualPiece piece)
        {
            Instance = instance;
            Piece = piece;
        }
    }
}
