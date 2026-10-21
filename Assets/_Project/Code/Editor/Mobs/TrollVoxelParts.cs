using _Project.Code.Editor.Vox;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Воксельные части тролля: маленькая голова с клыками на массивном торсе, пузо, кулаки и босые стопы.</summary>
    /// <remarks>
    /// Нарисованы половиной арт-вокселя в размерах арматуры <c>Tools/Blender/build_troll_rig.py</c>: префаб арматуры
    /// увеличивает тролля целиком, и в мире воксель части совпадает с общей арт-сеткой. Пивоты стоят в началах костей.
    /// </remarks>
    public static class TrollVoxelParts
    {
        public const float VOXEL_SIZE = CharacterCatalogLimits.ART_VOXEL_SIZE * 0.5f;

        private const byte SKIN = 1;
        private const byte SKIN_SHADOW = 2;
        private const byte SKIN_LIGHT = 3;
        private const byte BELLY_SKIN = 4;
        private const byte LEATHER = 5;
        private const byte DARK_LEATHER = 6;
        private const byte IVORY = 7;
        private const byte BLACK = 8;
        private const byte EYE = 9;
        private const byte ROPE = 10;
        private const int PALETTE_SIZE = 256;

        /// <summary>Торс от таза до низа головы; набедренная повязка свисает ниже таза.</summary>
        private const int TORSO_WIDTH = 40;
        private const int TORSO_HEIGHT = 38;
        private const int TORSO_DEPTH = 26;
        private const int TORSO_BACK_TO_PIVOT = 15;
        private const int LOINCLOTH_DROP = 8;

        /// <summary>Нижняя челюсть свисает под кость головы перед торсом, как рыло гоблина.</summary>
        private const int JAW_DROP = 2;
        private const int SKULL_WIDTH = 12;
        private const int SKULL_HEIGHT = 11;
        private const int SKULL_DEPTH = 12;
        private const int EAR_WIDTH = 2;
        private const int JAW_WIDTH = 14;
        private const int JAW_OUT = 2;
        private const int NOSE_OUT = 2;
        private const int JAW_HINGE_HEIGHT = JAW_DROP + 2;
        private const int JAW_BACK = 3;

        /// <summary>Верх головы: низкий широкий череп, тяжёлые надбровья, широкий нос и маленькие уши.</summary>
        public static Mesh Head()
        {
            int width = SKULL_WIDTH + EAR_WIDTH * 2;
            int left = EAR_WIDTH;
            int face = SKULL_DEPTH - 1;
            VoxelCells cells = Cells(width, JAW_DROP + SKULL_HEIGHT, SKULL_DEPTH + JAW_OUT + NOSE_OUT);
            cells.ChamferedBox(left, JAW_DROP, 0, SKULL_WIDTH, SKULL_HEIGHT, SKULL_DEPTH, SKIN);
            cells.Paint(left, JAW_DROP + SKULL_HEIGHT - 2, 0, SKULL_WIDTH, 2, SKULL_DEPTH, SKIN_SHADOW);

            // Низ передней половины принадлежит челюсти: закрытый рот заполняет его, открытый показывает полость.
            cells.Box(left, JAW_DROP, JAW_BACK, SKULL_WIDTH, JAW_DROP + 1, SKULL_DEPTH - JAW_BACK, 0);
            cells.Paint(left, JAW_HINGE_HEIGHT + 1, JAW_BACK, SKULL_WIDTH, 1, SKULL_DEPTH - JAW_BACK, BLACK);

            // Широкий плоский нос с ноздрями над ртом.
            int noseLeft = left + 3;
            int noseLow = JAW_DROP + 4;
            cells.Box(noseLeft, noseLow, face + 1, 6, 3, NOSE_OUT, SKIN_LIGHT);
            cells.Box(noseLeft + 1, noseLow + 3, face + 1, 4, 1, 1, SKIN_LIGHT);
            cells.Paint(noseLeft + 1, noseLow, face + NOSE_OUT, 1, 1, 1, BLACK);
            cells.Paint(noseLeft + 4, noseLow, face + NOSE_OUT, 1, 1, 1, BLACK);

            AddEyesAndBrow(cells, left, face);
            AddEars(cells, left, SKULL_WIDTH);

            // Пивот — низ черепа над серединой головы: челюсть свисает ниже кости, затылок за ней.
            return cells.Build("Troll Head", new Vector3(width * 0.5f, JAW_DROP, SKULL_DEPTH * 0.5f - 1f));
        }

        /// <summary>Подвижная нижняя челюсть вместе с клыками: пивот сзади у углов рта.</summary>
        public static Mesh Jaw()
        {
            int width = SKULL_WIDTH + EAR_WIDTH * 2;
            int jawLeft = (width - JAW_WIDTH) / 2;
            int jawFront = SKULL_DEPTH - 1 + JAW_OUT;
            int jawDepth = SKULL_DEPTH - JAW_BACK + JAW_OUT;
            VoxelCells cells = Cells(width, JAW_DROP + SKULL_HEIGHT, SKULL_DEPTH + JAW_OUT + NOSE_OUT);
            cells.BoxWithCutVerticalEdges(jawLeft, 0, JAW_BACK, JAW_WIDTH, JAW_DROP + 3, jawDepth, SKIN);
            cells.Paint(jawLeft, 0, JAW_BACK, JAW_WIDTH, 1, jawDepth, SKIN_SHADOW);
            cells.Paint(jawLeft + 2, JAW_HINGE_HEIGHT, JAW_BACK, JAW_WIDTH - 4, 1, jawDepth, BLACK);

            // Клыки едут вместе с нижней губой и не остаются висеть на верхнем черепе.
            cells.Box(jawLeft + 2, JAW_DROP + 2, jawFront, 2, 3, 1, IVORY);
            cells.Box(jawLeft + JAW_WIDTH - 4, JAW_DROP + 2, jawFront, 2, 3, 1, IVORY);
            cells.Box(jawLeft + 2, JAW_DROP + 5, jawFront, 1, 1, 1, IVORY);
            cells.Box(jawLeft + JAW_WIDTH - 3, JAW_DROP + 5, jawFront, 1, 1, 1, IVORY);

            return cells.Build("Troll Jaw and Tusks", new Vector3(width * 0.5f, JAW_HINGE_HEIGHT, JAW_BACK));
        }

        /// <summary>
        /// Бочка корпуса с горбом: скруглённые бока, сужение к поясу и к плечам, поджатая поясница и выпирающая
        /// верхняя спина; грудь, пояс-верёвка и набедренная повязка спереди и сзади.
        /// </summary>
        public static Mesh Torso()
        {
            const int BELT_HEIGHT = 4;
            const int FLAP_WIDTH = 12;
            const int CHEST_LINE = 28;
            int height = LOINCLOTH_DROP + TORSO_HEIGHT;
            int bottom = LOINCLOTH_DROP;
            VoxelCells cells = Cells(TORSO_WIDTH, height, TORSO_DEPTH);

            foreach (TorsoLayer layer in TorsoLayers)
            {
                for (int y = layer.From; y <= layer.To; y++)
                    cells.RoundedLayer(bottom + y, layer.Side, TORSO_WIDTH - layer.Side, layer.Back, TORSO_DEPTH - layer.Front, layer.Round, SKIN);
            }

            // Покатые плечи светлее, складка под грудью и спина темнее: объём без автоградиента.
            cells.Paint(0, bottom + TORSO_HEIGHT - 6, 0, TORSO_WIDTH, 6, TORSO_DEPTH, SKIN_LIGHT);
            cells.Paint(6, bottom + CHEST_LINE, TORSO_DEPTH - 2, TORSO_WIDTH - 12, 1, 2, SKIN_SHADOW);
            cells.Paint(0, bottom, 0, TORSO_WIDTH, TORSO_HEIGHT - 6, 2, SKIN_SHADOW);

            // Пояс-верёвка по низу корпуса с узлом спереди.
            cells.Paint(0, bottom, 0, TORSO_WIDTH, BELT_HEIGHT, TORSO_DEPTH, DARK_LEATHER);
            cells.Paint(0, bottom + BELT_HEIGHT - 1, 0, TORSO_WIDTH, 1, TORSO_DEPTH, ROPE);
            cells.Box(TORSO_WIDTH / 2 - 2, bottom, TORSO_DEPTH - 4, 4, BELT_HEIGHT, 2, ROPE);

            // Лоскуты повязки свисают из-под пояса спереди и сзади; между ними ходят ноги.
            int flapLeft = (TORSO_WIDTH - FLAP_WIDTH) / 2;
            cells.Box(flapLeft, 0, TORSO_DEPTH - 5, FLAP_WIDTH, LOINCLOTH_DROP, 2, LEATHER);
            cells.Box(flapLeft, 0, 3, FLAP_WIDTH, LOINCLOTH_DROP, 2, LEATHER);
            cells.Paint(flapLeft, 0, 0, FLAP_WIDTH, 1, TORSO_DEPTH, DARK_LEATHER);
            cells.Box(flapLeft + 2, 0, TORSO_DEPTH - 5, 2, 1, 2, 0);
            cells.Box(flapLeft + FLAP_WIDTH - 5, 0, TORSO_DEPTH - 5, 3, 1, 2, 0);

            return cells.Build("Troll Torso and Loincloth", new Vector3(TORSO_WIDTH * 0.5f, LOINCLOTH_DROP, TORSO_BACK_TO_PIVOT));
        }

        /// <summary>Голое пузо: скруглённый выступ перед корпусом с пупком. Пивот — середина его задней грани.</summary>
        public static Mesh Belly()
        {
            const int WIDTH = 28;
            const int HEIGHT = 20;
            const int DEPTH = 8;
            VoxelCells cells = Cells(WIDTH, HEIGHT, DEPTH);
            cells.Box(2, 2, 0, WIDTH - 4, HEIGHT - 4, DEPTH, BELLY_SKIN);
            cells.Box(0, 4, 0, WIDTH, HEIGHT - 8, DEPTH - 2, BELLY_SKIN);
            cells.Box(4, 0, 0, WIDTH - 8, HEIGHT, DEPTH - 2, BELLY_SKIN);
            cells.Box(1, 3, 0, WIDTH - 2, HEIGHT - 6, DEPTH - 1, BELLY_SKIN);

            // Низ пуза в тени, нависает над поясом; пупок чуть ниже середины.
            cells.Paint(0, 0, 0, WIDTH, 3, DEPTH, SKIN_SHADOW);
            cells.Paint(WIDTH / 2 - 1, HEIGHT / 2 - 3, DEPTH - 1, 2, 2, 1, SKIN_SHADOW);
            cells.Paint(WIDTH / 2 - 1, HEIGHT / 2 - 3, DEPTH - 1, 1, 1, 1, BLACK);

            return cells.Build("Troll Belly", new Vector3(WIDTH * 0.5f, HEIGHT * 0.5f, 0f));
        }

        /// <summary>Кулак: куб с костяшками сверху спереди.</summary>
        public static Mesh Hand()
        {
            const int SIZE = 10;
            VoxelCells cells = Cells(SIZE, SIZE, SIZE + 1);
            cells.ChamferedBox(0, 0, 0, SIZE, SIZE, SIZE, SKIN);
            cells.Paint(0, 0, 0, SIZE, 2, SIZE, SKIN_SHADOW);
            cells.Paint(0, SIZE - 2, 0, SIZE, 2, SIZE, SKIN_LIGHT);

            for (int knuckle = 0; knuckle < 4; knuckle++)
                cells.Box(1 + knuckle * 2, SIZE - 4, SIZE, 2, 2, 1, SKIN_LIGHT);

            return cells.Build("Troll Hand", new Vector3(SIZE * 0.5f, SIZE * 0.5f, SIZE * 0.5f));
        }

        /// <summary>Босая широкая стопа с тремя пальцами. Пивот — щиколотка, подошва на земле.</summary>
        public static Mesh Foot()
        {
            const int WIDTH = 10;
            const int HEIGHT = 4;
            const int LENGTH = 15;
            const int HEEL_TO_ANKLE = 6;
            const int TOE_LENGTH = 2;
            VoxelCells cells = Cells(WIDTH, HEIGHT, LENGTH);
            cells.BoxWithCutVerticalEdges(0, 0, 0, WIDTH, HEIGHT, LENGTH - TOE_LENGTH, SKIN);
            cells.Paint(0, 0, 0, WIDTH, 1, LENGTH, SKIN_SHADOW);

            for (int toe = 0; toe < 3; toe++)
            {
                int toeLeft = 1 + toe * 3;
                cells.Box(toeLeft, 0, LENGTH - TOE_LENGTH, 2, 2, TOE_LENGTH, SKIN);
                cells.Paint(toeLeft, 0, LENGTH - 1, 2, 1, 1, IVORY);
            }

            return cells.Build("Troll Foot", new Vector3(WIDTH * 0.5f, HEIGHT, HEEL_TO_ANKLE));
        }

        /// <summary>Слои бочки снизу вверх: отступы от краёв торса и скругление углов, в вокселях.</summary>
        /// <remarks>Поясница поджата сзади, а верхняя спина выходит до самого края: так получается горб.</remarks>
        private static readonly TorsoLayer[] TorsoLayers =
        {
            new TorsoLayer(0, 1, 4, 4, 3, 4),
            new TorsoLayer(2, 3, 2, 3, 2, 5),
            new TorsoLayer(4, 21, 0, 2, 0, 7),
            new TorsoLayer(22, 29, 0, 0, 0, 7),
            new TorsoLayer(30, 33, 1, 0, 1, 7),
            new TorsoLayer(34, 35, 4, 1, 2, 6),
            new TorsoLayer(36, 37, 8, 3, 4, 5)
        };

        private readonly struct TorsoLayer
        {
            public readonly int From;
            public readonly int To;
            public readonly int Side;
            public readonly int Back;
            public readonly int Front;
            public readonly int Round;

            public TorsoLayer(int from, int to, int side, int back, int front, int round)
            {
                From = from;
                To = to;
                Side = side;
                Back = back;
                Front = front;
                Round = round;
            }
        }

        private static void AddEyesAndBrow(VoxelCells cells, int left, int face)
        {
            int eyes = JAW_DROP + 7;

            // Маленькие жёлтые глазки глубоко под сплошным надбровьем.
            cells.Paint(left + 2, eyes, face, 3, 2, 1, BLACK);
            cells.Paint(left + 7, eyes, face, 3, 2, 1, BLACK);
            cells.Paint(left + 3, eyes, face, 1, 1, 1, EYE);
            cells.Paint(left + 8, eyes, face, 1, 1, 1, EYE);
            cells.Box(left + 1, eyes + 2, face + 1, 10, 1, 1, SKIN_SHADOW);
            cells.Box(left + 1, eyes + 2, face, 10, 2, 1, SKIN_SHADOW);
        }

        private static void AddEars(VoxelCells cells, int left, int skullWidth)
        {
            int low = JAW_DROP + 5;
            int right = left + skullWidth;

            // Маленькие ушки торчат в стороны и вверх: голова читается маленькой.
            cells.Box(left - 2, low, 4, 2, 3, 2, SKIN);
            cells.Box(left - 2, low + 3, 4, 1, 1, 2, SKIN);
            cells.Box(right, low, 4, 2, 3, 2, SKIN);
            cells.Box(right + 1, low + 3, 4, 1, 1, 2, SKIN);
            cells.Paint(left - 2, low, 5, 1, 2, 1, SKIN_SHADOW);
            cells.Paint(right + 1, low, 5, 1, 2, 1, SKIN_SHADOW);
        }

        private static VoxelCells Cells(int width, int height, int depth)
        {
            return new VoxelCells(width, height, depth, Palette(), VOXEL_SIZE);
        }

        /// <remarks>Кожа гоблинов, только темнее и серее: тролль из той же шайки.</remarks>
        private static Color32[] Palette()
        {
            Color32[] palette = new Color32[PALETTE_SIZE];
            palette[SKIN] = new Color32(92, 118, 78, 255);
            palette[SKIN_SHADOW] = new Color32(62, 82, 54, 255);
            palette[SKIN_LIGHT] = new Color32(118, 142, 99, 255);
            palette[BELLY_SKIN] = new Color32(128, 146, 104, 255);
            palette[LEATHER] = new Color32(122, 86, 56, 255);
            palette[DARK_LEATHER] = new Color32(70, 48, 34, 255);
            palette[IVORY] = new Color32(232, 222, 184, 255);
            palette[BLACK] = new Color32(26, 30, 22, 255);
            palette[EYE] = new Color32(226, 196, 74, 255);
            palette[ROPE] = new Color32(150, 120, 80, 255);

            return palette;
        }
    }
}
