namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Одна пара ног — пояс: где он стоит вдоль корпуса и какие у его ног размеры.
    /// </summary>
    /// <remarks>
    /// Ноги шагатель раскладывает парами «левая, правая», а не по одной, потому что почти
    /// все его правила парные: стопа не заступает за соседку по поясу, приставной шаг
    /// ведёт одна нога пары, а вторая подтягивается, разведение стоп держит расстояние
    /// именно между ними. У двуногого пояс один, у четвероногого два — плечевой и тазовый.
    ///
    /// <b>Смещение — вдоль курса корпуса от корня, в метрах.</b> Корень остаётся ступнями
    /// сущности, как и у игрока; у двуногого смещение нулевое, и его таз стоит ровно над
    /// корнем. У четвероногого передний пояс впереди корня, задний позади.
    ///
    /// Размеры у каждого пояса свои: задние ноги зверя бывают длиннее передних. Поля рук
    /// в <see cref="CharacterProportions"/> шагатель не читает.
    /// </remarks>
    public readonly struct LegPairLayout
    {
        /// <summary>Насколько пояс вынесен вперёд от корня вдоль курса корпуса. Позади — отрицательное.</summary>
        public readonly float ForwardOffset;

        /// <summary>Размеры ног этого пояса: высота таза, вылет, ширина стойки.</summary>
        public readonly CharacterProportions Body;

        /// <summary>Задний край участка тела, который несёт этот пояс, вдоль курса от корня.</summary>
        public readonly float GroundFrom;

        /// <summary>Передний край участка тела, который несёт этот пояс.</summary>
        public readonly float GroundTo;

        /// <summary>Полуширина тела над этим поясом.</summary>
        public readonly float GroundHalfWidth;

        /// <summary>Пояс, который отвечает только за опору под собственной точкой.</summary>
        public LegPairLayout(float forwardOffset, CharacterProportions body)
            : this(forwardOffset, body, forwardOffset, forwardOffset, 0f)
        {
        }

        /// <remarks>
        /// Участок тела нужен вынесенному поясу, чтобы знать, над чем висит его половина
        /// корпуса. Опору пояс берёт наибольшую под всем участком, а не под своей точкой:
        /// иначе голова, вынесенная на полметра вперёд, въезжает в уступ раньше, чем пояс
        /// до него доходит, а угол ступеньки режет брюхо между поясами.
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
