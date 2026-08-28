using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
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

        private bool _isDrawn;
        private bool _hasApplied;

        public WeaponAssembly(CharacterRigView view, List<WeaponPieceObject> pieces)
        {
            _view = view;
            _pieces = pieces;
        }

        /// <summary>Вынуто ли оружие в том виде, в котором его последний раз поставили.</summary>
        public bool IsDrawn => _isDrawn;

        /// <summary>Ставит куски по состоянию оружия. Повторный вызов с тем же состоянием ничего не делает.</summary>
        public void SetDrawn(bool isDrawn)
        {
            if (_hasApplied && _isDrawn == isDrawn)
                return;

            _isDrawn = isDrawn;
            _hasApplied = true;

            for (int index = 0; index < _pieces.Count; index++)
                Apply(_pieces[index], isDrawn);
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

        private void Apply(WeaponPieceObject piece, bool isDrawn)
        {
            WeaponVisualPlacement placement = piece.Piece.PlacementOf(isDrawn);

            if (piece.Instance == null)
                return;

            piece.Instance.SetActive(placement.IsVisible);

            if (placement.IsVisible == false)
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
