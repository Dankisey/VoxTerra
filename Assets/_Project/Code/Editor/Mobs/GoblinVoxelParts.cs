using System.Collections.Generic;
using _Project.Code.Editor.Vox;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Воксельные части гоблина на общей арт-сетке игрока в размерах человеческой арматуры.</summary>
    /// <remarks>Общий VoxMeshBuilder сохраняет цвета граней и убирает скрытые грани; масштаб рига уменьшает меши вместе с костями.</remarks>
    public static class GoblinVoxelParts
    {
        private const byte SKIN = 1;
        private const byte SKIN_SHADOW = 2;
        private const byte SKIN_LIGHT = 3;
        private const byte LEATHER = 4;
        private const byte DARK_LEATHER = 5;
        private const byte IVORY = 6;
        private const byte BLACK = 7;
        private const byte EAR = 8;
        private const byte BUCKLE = 9;
        private const int PALETTE_SIZE = 256;
        private const int SNOUT_DROP = 2;

        /// <summary>Голова по мотивам бокоблина без рогов и клыков: низкий череп, рыло с носом-пятачком и широким ртом, длинные уши.</summary>
        public static Mesh Head()
        {
            const int HEAD_LEFT = 5;
            const int HEAD_WIDTH = 12;
            const int HEAD_HEIGHT = 10;
            const int HEAD_DEPTH = 10;
            const int SNOUT_LENGTH = 2;
            const int FACE = HEAD_DEPTH - 1;
            Cells cells = new Cells(HEAD_LEFT * 2 + HEAD_WIDTH, SNOUT_DROP + HEAD_HEIGHT, HEAD_DEPTH + SNOUT_LENGTH);
            cells.ChamferedBox(HEAD_LEFT, SNOUT_DROP, 0, HEAD_WIDTH, HEAD_HEIGHT, HEAD_DEPTH, SKIN);
            AddSnout(cells, FACE);
            AddEars(cells);
            AddEyes(cells, FACE);

            // Пивот на низе черепа: рыло висит ниже кости Head перед торсом.
            return cells.Build("Goblin Head", new Vector3(11f, SNOUT_DROP, HEAD_DEPTH * 0.5f));
        }

        /// <summary>Торс без шеи, как у игрока: стоячий блок со срезанными вертикальными рёбрами, небольшое брюшко, пояс и повязка.</summary>
        public static Mesh Torso()
        {
            const int WIDTH = 8;
            const int HEIGHT = 12;
            const int DEPTH = 7;
            const int BELLY = 1;
            const int FRONT = DEPTH - 1;
            // Спина на 4 вокселя за пивотом: застрявшая со спины стрела прячет наконечник в настоящем меше.
            const float BACK_TO_PIVOT = 4f;
            Cells cells = new Cells(WIDTH, HEIGHT, DEPTH + BELLY);
            cells.BoxWithCutVerticalEdges(0, 0, 0, WIDTH, HEIGHT, DEPTH, SKIN);
            // Пояс по самому низу торса, брюшко нависает над ним.
            cells.Box(2, 2, DEPTH, 4, 3, BELLY, SKIN);
            cells.Paint(2, 2, DEPTH, 4, 1, BELLY, SKIN_SHADOW);
            cells.Paint(0, 0, 0, WIDTH, 2, DEPTH, DARK_LEATHER);
            cells.Paint(3, 0, FRONT, 2, 2, 1, BUCKLE);

            // Ремень колчана идёт от пояса через плечо и виден спереди и сзади.
            for (int y = 2; y < HEIGHT; y++)
            {
                int x = (y - 2) * (WIDTH - 1) / (HEIGHT - 3);
                cells.Paint(x, y, FRONT, 1, 1, BELLY + 1, DARK_LEATHER);
                cells.Paint(x, y, 0, 1, 1, 1, DARK_LEATHER);
            }

            return cells.Build("Goblin Torso and Belt", new Vector3(WIDTH * 0.5f, 0f, BACK_TO_PIVOT));
        }

        public static Mesh Hand()
        {
            Cells cells = new Cells(4, 4, 4);
            cells.Box(0, 0, 0, 4, 4, 4, SKIN);
            cells.Paint(0, 0, 0, 4, 1, 4, SKIN_SHADOW);
            cells.Paint(0, 3, 0, 4, 1, 4, SKIN_LIGHT);

            return cells.Build("Goblin Hand", new Vector3(2f, 2f, 2f));
        }

        public static Mesh Boot()
        {
            Cells cells = new Cells(3, 3, 6);
            cells.Box(0, 0, 0, 3, 1, 6, DARK_LEATHER);
            cells.Box(0, 1, 0, 3, 1, 5, LEATHER);
            cells.Box(0, 2, 0, 3, 1, 3, LEATHER);

            // Пивот на общей щиколотке 0.125 м: подошва стоит на земле.
            return cells.Build("Goblin Boot", new Vector3(1.5f, 2f, 2f));
        }

        private static void AddSnout(Cells cells, int face)
        {
            const int SNOUT_LEFT = 7;
            const int SNOUT_WIDTH = 8;
            const int SNOUT_HEIGHT = 6;
            const int SNOUT_DEPTH = 1;
            const int MOUTH = 1;
            int snoutFront = face + SNOUT_DEPTH;
            cells.BoxWithCutVerticalEdges(SNOUT_LEFT, 0, face, SNOUT_WIDTH, SNOUT_HEIGHT, SNOUT_DEPTH + 1, SKIN);
            cells.Paint(SNOUT_LEFT, 0, face, SNOUT_WIDTH, 1, SNOUT_DEPTH + 1, SKIN_SHADOW);

            // Широкий рот на плоском рыле; нижняя губа выступает, клыков нет.
            cells.Paint(SNOUT_LEFT, MOUTH, snoutFront, SNOUT_WIDTH, 1, 1, BLACK);
            cells.Box(SNOUT_LEFT + 1, 0, snoutFront + 1, SNOUT_WIDTH - 2, 1, 1, SKIN_SHADOW);

            // Плоский пятачок на рыле: скруглённые углы и вертикальные ноздри.
            const int NOSE_DEPTH = 1;
            int noseFront = snoutFront + NOSE_DEPTH;
            cells.Box(SNOUT_LEFT + 1, 3, snoutFront + 1, SNOUT_WIDTH - 2, 2, NOSE_DEPTH, SKIN_LIGHT);
            cells.Box(SNOUT_LEFT + 2, 2, snoutFront + 1, SNOUT_WIDTH - 4, 4, NOSE_DEPTH, SKIN_LIGHT);
            cells.Paint(SNOUT_LEFT + 2, 3, noseFront, 1, 2, 1, BLACK);
            cells.Paint(SNOUT_LEFT + 5, 3, noseFront, 1, 2, 1, BLACK);
        }

        private static void AddEars(Cells cells)
        {
            const int EAR_BACK = 3;
            const int EAR_DEPTH = 2;
            const int EAR_FRONT = EAR_BACK + EAR_DEPTH - 1;
            const int EAR_LOW = SNOUT_DROP + 5;
            int[] heights = { 4, 3, 3, 2, 1 };

            // Длинные уши торчат в стороны, верхний край сходит к острому кончику.
            for (int step = 0; step < heights.Length; step++)
            {
                int height = heights[step];
                int left = 4 - step;
                int right = 17 + step;
                cells.Box(left, EAR_LOW, EAR_BACK, 1, height, EAR_DEPTH, SKIN);
                cells.Box(right, EAR_LOW, EAR_BACK, 1, height, EAR_DEPTH, SKIN);
                cells.Paint(left, EAR_LOW, EAR_FRONT, 1, height - 1, 1, EAR);
                cells.Paint(right, EAR_LOW, EAR_FRONT, 1, height - 1, 1, EAR);
            }
        }

        private static void AddEyes(Cells cells, int face)
        {
            const int EYES = SNOUT_DROP + 5;

            // Глаза над рылом под сведёнными бровями; белки только на высоте глаз.
            cells.Paint(7, EYES, face, 2, 2, 1, IVORY);
            cells.Paint(13, EYES, face, 2, 2, 1, IVORY);
            cells.Paint(8, EYES, face, 1, 1, 1, BLACK);
            cells.Paint(13, EYES, face, 1, 1, 1, BLACK);

            // Брови выступают и опускаются к переносице.
            cells.Box(6, EYES + 3, face + 1, 2, 1, 1, SKIN_SHADOW);
            cells.Box(8, EYES + 2, face + 1, 2, 1, 1, SKIN_SHADOW);
            cells.Box(14, EYES + 3, face + 1, 2, 1, 1, SKIN_SHADOW);
            cells.Box(12, EYES + 2, face + 1, 2, 1, 1, SKIN_SHADOW);
        }

        private sealed class Cells
        {
            private const int EDGE_SIDES = 2;

            private readonly byte[,,] _colors;
            private readonly int3 _size;

            public Cells(int width, int height, int depth)
            {
                _size = new int3(width, height, depth);
                _colors = new byte[width, height, depth];
            }

            public void Box(int x, int y, int z, int width, int height, int depth, byte color)
            {
                for (int vx = x; vx < x + width; vx++)
                {
                    for (int vy = y; vy < y + height; vy++)
                    {
                        for (int vz = z; vz < z + depth; vz++)
                            _colors[vx, vy, vz] = color;
                    }
                }
            }

            /// <summary>Блок без вокселей на рёбрах и углах: срез в один воксель, как у головы игрока.</summary>
            public void ChamferedBox(int x, int y, int z, int width, int height, int depth, byte color)
            {
                for (int vx = x; vx < x + width; vx++)
                {
                    for (int vy = y; vy < y + height; vy++)
                    {
                        for (int vz = z; vz < z + depth; vz++)
                        {
                            int outerSides = IsOuter(vx, x, width) + IsOuter(vy, y, height) + IsOuter(vz, z, depth);
                            bool isOnEdge = outerSides >= EDGE_SIDES;

                            if (isOnEdge == false)
                                _colors[vx, vy, vz] = color;
                        }
                    }
                }
            }

            /// <summary>Блок без вокселей только на вертикальных рёбрах: верх и низ плоские, как у торса игрока.</summary>
            public void BoxWithCutVerticalEdges(int x, int y, int z, int width, int height, int depth, byte color)
            {
                for (int vx = x; vx < x + width; vx++)
                {
                    for (int vy = y; vy < y + height; vy++)
                    {
                        for (int vz = z; vz < z + depth; vz++)
                        {
                            int outerSides = IsOuter(vx, x, width) + IsOuter(vz, z, depth);
                            bool isOnVerticalEdge = outerSides >= EDGE_SIDES;

                            if (isOnVerticalEdge == false)
                                _colors[vx, vy, vz] = color;
                        }
                    }
                }
            }

            /// <summary>Перекрашивает только уже заполненные воксели: срезанные рёбра остаются пустыми.</summary>
            public void Paint(int x, int y, int z, int width, int height, int depth, byte color)
            {
                for (int vx = x; vx < x + width; vx++)
                {
                    for (int vy = y; vy < y + height; vy++)
                    {
                        for (int vz = z; vz < z + depth; vz++)
                        {
                            if (_colors[vx, vy, vz] != 0)
                                _colors[vx, vy, vz] = color;
                        }
                    }
                }
            }

            public Mesh Build(string name, Vector3 pivot)
            {
                List<VoxVoxel> voxels = Voxels();
                VoxModel model = new VoxModel(VoxMeshBuilder.ToFileAxes(_size), voxels.ToArray(), Palette(), true, 1);

                return VoxMeshBuilder.Build(model, CharacterCatalogLimits.ART_VOXEL_SIZE, pivot, name);
            }

            private static int IsOuter(int value, int start, int length)
            {
                bool isOuter = value == start || value == start + length - 1;

                return isOuter ? 1 : 0;
            }

            private List<VoxVoxel> Voxels()
            {
                List<VoxVoxel> voxels = new List<VoxVoxel>();

                for (int x = 0; x < _size.x; x++)
                {
                    for (int y = 0; y < _size.y; y++)
                    {
                        for (int z = 0; z < _size.z; z++)
                        {
                            byte color = _colors[x, y, z];

                            if (color != 0)
                                voxels.Add(new VoxVoxel((byte)x, (byte)z, (byte)y, color));
                        }
                    }
                }

                return voxels;
            }

            private static Color32[] Palette()
            {
                Color32[] palette = new Color32[PALETTE_SIZE];
                palette[SKIN] = new Color32(108, 157, 78, 255);
                palette[SKIN_SHADOW] = new Color32(69, 110, 51, 255);
                palette[SKIN_LIGHT] = new Color32(143, 183, 103, 255);
                palette[LEATHER] = new Color32(135, 94, 60, 255);
                palette[DARK_LEATHER] = new Color32(73, 50, 36, 255);
                palette[IVORY] = new Color32(240, 230, 188, 255);
                palette[BLACK] = new Color32(28, 36, 21, 255);
                palette[EAR] = new Color32(164, 133, 89, 255);
                palette[BUCKLE] = new Color32(193, 157, 91, 255);

                return palette;
            }
        }
    }
}
