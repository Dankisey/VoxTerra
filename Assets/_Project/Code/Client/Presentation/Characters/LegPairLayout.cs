namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Одна пара ног — пояс: где он стоит вдоль корпуса и какие у его ног размеры.</summary>
    /// <remarks>
    /// Парами, потому что почти все правила шагателя парные: стопа не заступает за соседку,
    /// приставной шаг ведёт одна нога пары, разведение держит расстояние между ними. У двуногого
    /// пояс один и стоит над корнем, у четвероногого два — впереди и позади корня.
    /// </remarks>
    public readonly struct LegPairLayout
    {
        private const float NO_BODY_WIDTH = 0f;

        /// <summary>Насколько пояс вынесен вперёд от корня вдоль курса корпуса. Позади — отрицательное.</summary>
        public readonly float ForwardOffset;

        /// <summary>Размеры ног этого пояса. Поля рук шагатель не читает.</summary>
        public readonly CharacterProportions Body;

        /// <summary>Задний край участка тела, который несёт этот пояс, вдоль курса от корня.</summary>
        public readonly float GroundFrom;

        /// <summary>Передний край участка тела, который несёт этот пояс.</summary>
        public readonly float GroundTo;

        /// <summary>Полуширина тела над этим поясом.</summary>
        public readonly float GroundHalfWidth;

        /// <summary>Пояс, который ищет опору только под собственной точкой.</summary>
        public LegPairLayout(float forwardOffset, CharacterProportions body)
            : this(forwardOffset, body, forwardOffset, forwardOffset, NO_BODY_WIDTH)
        {
        }

        /// <remarks>
        /// Опору пояс берёт наибольшую под всем своим участком тела: иначе вынесенная голова въезжает
        /// в уступ раньше пояса, а угол ступеньки режет брюхо между поясами.
        /// </remarks>
        public LegPairLayout(float forwardOffset, CharacterProportions body, float groundFrom, float groundTo, float groundHalfWidth)
        {
            ForwardOffset = forwardOffset;
            Body = body;
            GroundFrom = groundFrom;
            GroundTo = groundTo;
            GroundHalfWidth = groundHalfWidth;
        }
    }
}
