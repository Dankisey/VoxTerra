namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Слот кости в арматуре существа — имя, по которому кость спрашивают код и конфиги.
    /// </summary>
    /// <remarks>
    /// Это замена <c>HumanBodyBones</c>. Гуманоидный аватар Unity бывает только у двуногих,
    /// а четвероногому нужен тот же путь отображения, что и игроку, — поэтому аватара
    /// в проекте не осталось, см. «Тела существ» в <c>.claude/decisions.md</c>.
    ///
    /// <b>Слот — это ещё не кость.</b> Какая кость иерархии стоит в слоте, говорит
    /// <see cref="CreatureRigDefinition"/> своего вида. Набор слотов у каждого вида свой,
    /// и незаполненные слоты — норма, поэтому перечисление общее на все виды сразу.
    ///
    /// Значения записаны явно и не переиспользуются: слот лежит в ассетах частей тела
    /// и моделей оружия, и сдвиг нумерации при вставке нового элемента в середину перевесил
    /// бы половину частей на чужие кости. По сети слот при этом не едет вовсе — часть тела
    /// известна сети своим номером, — поэтому тип перечисления обычный, а не байтовый:
    /// массив байтовых значений Unity сериализует не списком, а строкой, и читать её руками
    /// в ассете невозможно.
    /// </remarks>
    public enum CreatureBone
    {
        None = 0,
        Hips = 1,
        Spine = 2,
        Chest = 3,
        UpperChest = 4,
        Neck = 5,
        Head = 6,
        LeftShoulder = 7,
        LeftUpperArm = 8,
        LeftLowerArm = 9,
        LeftHand = 10,
        RightShoulder = 11,
        RightUpperArm = 12,
        RightLowerArm = 13,
        RightHand = 14,
        LeftUpperLeg = 15,
        LeftLowerLeg = 16,
        LeftFoot = 17,
        RightUpperLeg = 18,
        RightLowerLeg = 19,
        RightFoot = 20,
        WeaponSocket = 21,

        // Передние ноги четвероногого. Задние занимают те же слоты, что ноги двуногого:
        // это тоже ноги от таза, и заводить им второе имя незачем.
        LeftFrontUpperLeg = 22,
        LeftFrontLowerLeg = 23,
        LeftFrontFoot = 24,
        RightFrontUpperLeg = 25,
        RightFrontLowerLeg = 26,
        RightFrontFoot = 27,
        Tail = 28
    }
}
