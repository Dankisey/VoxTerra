using _Project.Code.Client.Presentation.Characters.Locomotion;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Общие виды слоёв; каждый владелец задаёт порядок нужных ему слоёв.</summary>
    public enum PoseLayerKind
    {
        /// <summary>Стопы от шагателя.</summary>
        Stepper = 0,

        /// <summary>Таз, кисти и голова от вторичного движения тела.</summary>
        BodyMotion = 1,

        /// <summary>Удар или телесная способность: корпус, ведущая кисть, стопа пинка.</summary>
        Strike = 2,

        /// <summary>Вторая кисть: на рукояти, на ножнах или по дуге удара.</summary>
        OffHand = 3,

        /// <summary>Натяжение лука: корпус и обе кисти.</summary>
        Bow = 4,

        /// <summary>Отклонение корпуса от попадания — добавка поверх собранного.</summary>
        DamageLean = 5,

        /// <summary>Лазание, подтягивание и карниз — поверх позы под ним.</summary>
        Climb = 6,

        /// <summary>Плавание: корпус вдоль скорости, гребки, удары ногами.</summary>
        Swim = 7,

        /// <summary>Планер: тело под крылом, кисти на перекладине.</summary>
        Glide = 8,

        /// <summary>Посадка в прерывании с опорой на руки.</summary>
        StaggerSeat = 9,

        /// <summary>Круговое покачивание головы в прерывании — добавка в осях головы.</summary>
        StaggerHead = 10,

        /// <summary>Движение хвоста от скорости и поворота тела.</summary>
        Tail = 11,

        /// <summary>Дыхание и спокойное движение тела.</summary>
        Idle = 12,

        /// <summary>Наклон полёта, удержание головы и следование ног за перепонкой.</summary>
        Flight = 13,

        /// <summary>Взмах и складывание крыльев.</summary>
        Wings = 14,

        /// <summary>Падение и низкая поза крылатого в прерывании.</summary>
        FlyingStagger = 15,

        /// <summary>Просвет корпуса перед постановкой опорных конечностей.</summary>
        GroundClearance = 16,

        /// <summary>Кисти крыльев и стопы на наземной опоре.</summary>
        GroundSupport = 17,

        /// <summary>Просвет всей смешанной позы на посадке и отрыве.</summary>
        TransitionClearance = 18,

        /// <summary>Пузо, подпрыгивающее от хода таза.</summary>
        Belly = 19,

        /// <summary>Тело в чужой руке или в полёте броска: болтается на весу и кувыркается.</summary>
        Carried = 20,

        /// <summary>Кисть тянется к точке мира: хватает то, что стоит не там, где ждала дорожка.</summary>
        HandReach = 21
    }
}
