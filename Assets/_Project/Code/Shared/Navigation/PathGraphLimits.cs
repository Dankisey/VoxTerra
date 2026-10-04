using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Размеры и пределы графа связности: кусок мира, самые дальние ходы, самая крупная фигура.</summary>
    /// <remarks>
    /// Статический класс ради заданий Burst: строитель графа и поиск читают эти числа изнутри задания.
    ///
    /// Граф строится одним эталонным телом в блок шириной и высотой, а переходы — самыми дальними ходами,
    /// какие разрешены виду. Поэтому ответ «пути нет» честен для любого вида в этих пределах: виду с ходом
    /// дальше предела граф мог бы отказать зря, и такой вид не проходит проверку настроек.
    /// </remarks>
    public static class PathGraphLimits
    {
        /// <summary>Сторона куска мира в блоках, степень двойки.</summary>
        public const int PIECE_SIZE = 8;

        public const int PIECE_SHIFT = 3;

        public const int PIECE_VOLUME = PIECE_SIZE * PIECE_SIZE * PIECE_SIZE;

        /// <summary>Кусков вдоль стороны чанка.</summary>
        public const int PIECES_PER_CHUNK_SIDE = WorldConstants.CHUNK_SIZE / PIECE_SIZE;

        public const int PIECES_PER_CHUNK = PIECES_PER_CHUNK_SIDE * PIECES_PER_CHUNK_SIDE * PIECES_PER_CHUNK_SIDE;

        /// <summary>Насколько ниже висящего в прыжке или полёте тела искать землю под ним, в блоках.</summary>
        public const int BODY_GROUND_DEPTH = 8;

        /// <summary>
        /// Насколько ниже цели в воздухе искать землю под ней, в блоках. Игрок сможет летать, а питомец
        /// должен догонять его по земле: путь ведёт под летящего.
        /// </summary>
        public const int GOAL_GROUND_DEPTH = 64;

        /// <summary>Самый глубокий сход, который граф знает, в блоках.</summary>
        public const int MAX_FALL = 8;

        /// <summary>Самый длинный прыжок, который граф знает, в блоках.</summary>
        public const int MAX_JUMP = 4;

        /// <summary>Самый высокий подъём — ступень или вскарабкивание, — который граф знает, в блоках.</summary>
        public const int MAX_RISE = 6;

        /// <summary>Самое широкое тело, проход для которого граф проверяет, в блоках.</summary>
        public const int MAX_WIDTH = 6;

        /// <summary>Самое высокое тело, проход для которого граф проверяет, в блоках.</summary>
        public const int MAX_HEIGHT = 8;

        /// <summary>Эталонное тело: блок шириной и меньше блока высотой.</summary>
        private const float BODY_RADIUS = 0.45f;

        private const float BODY_HEIGHT = 0.9f;

        /// <summary>Зазор, чтобы тело в N блоков шириной или высотой занимало ровно N блоков.</summary>
        private const float FIT_MARGIN = 0.1f;

        /// <summary>Кусок, в котором лежит клетка.</summary>
        public static int3 PieceOf(int3 cell)
        {
            return cell >> PIECE_SHIFT;
        }

        public static int3 PieceOrigin(int3 piece)
        {
            return piece << PIECE_SHIFT;
        }

        public static int3 CellAt(int3 piece, int index)
        {
            int x = index & (PIECE_SIZE - 1);
            int z = (index >> PIECE_SHIFT) & (PIECE_SIZE - 1);
            int y = index >> (PIECE_SHIFT * 2);

            return PieceOrigin(piece) + new int3(x, y, z);
        }

        /// <summary>Смещение куска внутри чанка по номеру; нижний слой кусков — первые номера.</summary>
        public static int3 PieceOffsetInChunk(int index)
        {
            int x = index % PIECES_PER_CHUNK_SIDE;
            int z = index / PIECES_PER_CHUNK_SIDE % PIECES_PER_CHUNK_SIDE;
            int y = index / (PIECES_PER_CHUNK_SIDE * PIECES_PER_CHUNK_SIDE);

            return new int3(x, y, z);
        }

        public static int IndexOf(int3 cell)
        {
            int3 local = cell & (PIECE_SIZE - 1);

            return (local.y << (PIECE_SHIFT * 2)) | (local.z << PIECE_SHIFT) | local.x;
        }

        /// <summary>Тело, которым размечаются области: ходит шагом, всходит и сходит на блок, плавает.</summary>
        /// <remarks>
        /// Плавает, чтобы граф знал путь через воду для пловцов. Неплавающему он может сказать «путь есть»
        /// зря — подробный поиск это опровергнет; см. долги.
        /// </remarks>
        public static PathAgent RegionBody()
        {
            return new PathAgent
            {
                Radius = BODY_RADIUS,
                Height = BODY_HEIGHT,
                StepBlocks = 1,
                FallBlocks = 1,
                CanSwim = true
            };
        }

        /// <summary>Тело, которым ищутся переходы: самые дальние ходы, какие граф знает.</summary>
        public static PathAgent LinkBody()
        {
            PathAgent body = RegionBody();
            body.FallBlocks = MAX_FALL;
            body.JumpBlocks = MAX_JUMP;
            body.ClimbBlocks = MAX_RISE;

            return body;
        }

        /// <summary>Тело заданной ширины и высоты в блоках — для проверки, пройдёт ли оно переход.</summary>
        public static PathAgent BodyOfSize(int widthBlocks, int heightBlocks)
        {
            PathAgent body = RegionBody();
            body.Radius = widthBlocks * 0.5f - FIT_MARGIN * 0.5f;
            body.Height = heightBlocks - FIT_MARGIN;

            return body;
        }

        /// <summary>Сколько целых блоков в высоту занимает тело.</summary>
        public static int HeightBlocksOf(PathAgent agent)
        {
            return math.max(1, (int)math.ceil(agent.Height - FIT_MARGIN * 0.5f));
        }
    }
}
