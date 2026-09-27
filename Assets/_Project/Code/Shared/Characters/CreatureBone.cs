namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Слот кости в арматуре существа — имя, по которому кость спрашивают код и конфиги.
    /// Какая кость иерархии в нём стоит, говорит <see cref="CreatureRigDefinition"/> вида.
    /// </summary>
    /// <remarks>
    /// Замена <c>HumanBodyBones</c>: аватар бывает только у двуногих («Тела существ»
    /// в <c>.claude/decisions.md</c>). Перечисление общее на все виды, незаполненные слоты — норма.
    ///
    /// Значения явные и не переиспользуются: слот лежит в ассетах частей и моделей оружия.
    /// Тип обычный, а не байтовый: по сети слот не едет, а массив байтовых enum Unity пишет
    /// в ассет строкой, которую руками не прочесть.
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

        // Передние ноги четвероногого. Задние занимают слоты ног двуногого: это тоже ноги
        // от таза, и второе имя им незачем.
        LeftFrontUpperLeg = 22,
        LeftFrontLowerLeg = 23,
        LeftFrontFoot = 24,
        RightFrontUpperLeg = 25,
        RightFrontLowerLeg = 26,
        RightFrontFoot = 27,
        Tail = 28
    }
}
