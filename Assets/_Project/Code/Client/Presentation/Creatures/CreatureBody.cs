using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>
    /// Собранное существо на экране: объект, его арматура и шагатель его ног.
    /// </summary>
    /// <remarks>
    /// Обычный класс, а не <c>MonoBehaviour</c>: логики в нём нет, а владеет им тот, кто
    /// существо создал, — сейчас отладочный водитель, в вехе M7 реестр мобов. Корень объекта —
    /// это ступни существа, как у игрока: двигают его снаружи, а кости правит
    /// <see cref="CreaturePoser"/>.
    /// </remarks>
    public sealed class CreatureBody
    {
        public CreatureBody(
            CreatureSpecies species,
            GameObject root,
            CharacterRigView rig,
            FootPlacement feet,
            LegPairLayout[] pairs,
            CreatureBone[] footBones,
            Vector3 rearJointRest)
        {
            Species = species;
            Root = root;
            Rig = rig;
            Feet = feet;
            Pairs = pairs;
            FootBones = footBones;
            RearJointRest = rearJointRest;
        }

        public CreatureSpecies Species { get; }

        /// <summary>Корень существа: ступни, курс корпуса. Его двигает водитель.</summary>
        public GameObject Root { get; }

        public CharacterRigView Rig { get; }

        public FootPlacement Feet { get; }

        /// <summary>Пояса ног, снятые с позы покоя арматуры.</summary>
        public LegPairLayout[] Pairs { get; }

        /// <summary>Кость стопы каждой ноги, в порядке ног шагателя.</summary>
        public CreatureBone[] FootBones { get; }

        /// <summary>Сустав заднего пояса в позе покоя, в осях корня. Вокруг него наклоняется корпус.</summary>
        public Vector3 RearJointRest { get; }

        /// <summary>
        /// Насколько сейчас включена волна корпуса, от нуля до единицы. Гаснет, пока пояс
        /// перепрыгивает перепад: на уступе зверь карабкается, а не скачет.
        /// </summary>
        public float WaveWeight { get; set; } = 1f;

        public void Destroy()
        {
            if (Root != null)
                Object.Destroy(Root);
        }
    }
}
