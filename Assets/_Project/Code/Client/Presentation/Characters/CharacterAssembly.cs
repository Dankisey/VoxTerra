using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Собранный персонаж: объекты частей, растяжение торса и вспышка урона.</summary>
    /// <remarks>
    /// Торс не висит на кости, а стоит на отрезке <c>Hips</c>→<c>UpperChest</c> и тянется по нему:
    /// иначе на стыке с головой при наклоне открывалась бы щель. Считается в осях арматуры —
    /// в мировых масштаб корня вошёл бы дважды. Обводку и призрак рисует общий для всех бойцов
    /// <c>BodyStatePainter</c>, а не сборка персонажа.
    /// </remarks>
    public sealed class CharacterAssembly
    {
        private readonly CreatureRigView _view;
        private readonly List<GameObject> _objects;
        private readonly List<MeshRenderer> _renderers;
        private readonly HumanoidTorsoBinding _torso;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        public CharacterAssembly(
            CreatureRigView view,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            Transform torso
        )
        {
            _view = view;
            _objects = objects;
            _renderers = renderers;
            _torso = new HumanoidTorsoBinding(view, torso);
        }

        public CreatureRigView View => _view;
        public IReadOnlyList<MeshRenderer> Renderers => _renderers;

        /// <summary>Ставит торс на отрезок между тазом и верхом груди и тянет его по длине отрезка.</summary>
        public void FitTorso()
        {
            _torso.Fit();
        }

        /// <summary>Добавляет к тонировке краткую вспышку, не создавая материалов.</summary>
        public void SetDamageFlash(Color color, float weight)
        {
            DamageFlashPainter.Paint(_renderers, _properties, color, weight);
        }

        /// <summary>Убирает все созданные объекты: при смене внешности и уходе персонажа.</summary>
        public void Destroy()
        {
            foreach (GameObject partObject in _objects)
            {
                if (partObject != null)
                    Object.Destroy(partObject);
            }

            _objects.Clear();
            _renderers.Clear();
        }
    }
}
