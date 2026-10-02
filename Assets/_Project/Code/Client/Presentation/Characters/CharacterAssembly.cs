using System.Collections.Generic;
using _Project.Code.Shared.Characters;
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
        private const float HALF = 0.5f;
        private const float UNSTRETCHED = 1f;

        private readonly CreatureRigView _view;
        private readonly List<GameObject> _objects;
        private readonly List<MeshRenderer> _renderers;
        private readonly Transform _torso;
        private readonly Transform _hips;
        private readonly Transform _upperChest;
        private readonly float _torsoRestLength;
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
            _torso = torso;
            _hips = view.BoneOf(CreatureBone.Hips);
            _upperChest = view.BoneOf(CreatureBone.UpperChest);
            _torsoRestLength = HumanRestSizes.Of(view).TorsoLength;
        }

        public CreatureRigView View => _view;
        public IReadOnlyList<MeshRenderer> Renderers => _renderers;

        /// <summary>Ставит торс на отрезок между тазом и верхом груди и тянет его по длине отрезка.</summary>
        public void FitTorso()
        {
            bool canFit = _torso != null && _hips != null && _upperChest != null && _torsoRestLength > 0f;

            if (canFit == false)
                return;

            Transform rig = _view.transform;
            Vector3 from = rig.InverseTransformPoint(_hips.position);
            Vector3 to = rig.InverseTransformPoint(_upperChest.position);
            Vector3 delta = to - from;
            float length = delta.magnitude;

            if (length <= Mathf.Epsilon)
                return;

            Vector3 up = delta / length;
            Quaternion rigInverse = Quaternion.Inverse(rig.rotation);
            Quaternion average = Quaternion.Slerp(rigInverse * _hips.rotation, rigInverse * _upperChest.rotation, HALF);
            Vector3 forward = Vector3.ProjectOnPlane(average * Vector3.forward, up);

            // Корпус наклонён вдоль оси растяжения — «вперёд» вырождается, берём любое перпендикулярное.
            if (forward.sqrMagnitude <= Mathf.Epsilon)
                forward = Vector3.ProjectOnPlane(Vector3.forward, up);

            _torso.localPosition = from;
            _torso.localRotation = Quaternion.LookRotation(forward.normalized, up);
            _torso.localScale = new Vector3(UNSTRETCHED, length / _torsoRestLength, UNSTRETCHED);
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
