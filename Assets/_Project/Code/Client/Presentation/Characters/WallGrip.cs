using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Есть ли за кистью или стопой лазающего настоящий блок, и где взяться, если нет.</summary>
    /// <remarks>
    /// Поза ставит конечности на плоскость стены, а стена бывает короче плоскости: кончается сверху,
    /// сбоку или снизу под кромкой. Без проверки кисть тянулась выше края, а стопа упиралась в воздух.
    /// Кисть без опоры соскальзывает вниз до верхнего края блока, а если внизу пусто — вбок к телу;
    /// стопа ищет стену глубже в пределах ноги, а без неё остаётся в позе прыжка.
    /// </remarks>
    public static class WallGrip
    {
        /// <summary>Насколько за точку на стене заглядывать в поисках блока, в метрах.</summary>
        private const float INTO_THE_WALL = 0.15f;

        private const float SEARCH_STEP = 0.1f;

        /// <summary>Шаг поиска стены вглубь, в метрах: мельче шага вдоль стены, чтобы стопа не висела далеко от грани.</summary>
        private const float DEPTH_STEP = 0.05f;

        public static bool HasWallBehind(IWorld world, Vector3 point, Vector3 toWall)
        {
            Vector3 inside = point + toWall * INTO_THE_WALL;
            int3 block = (int3)math.floor((float3)inside);

            return world.IsSolid(block);
        }

        /// <summary>Ближайшая стена дальше точки, не глубже <paramref name="maxDepth"/>: например, стена под карнизом для стопы.</summary>
        /// <param name="onWall">Точка перед найденной гранью с тем же зазором, что у обычной опоры.</param>
        public static bool TryFindWallAhead(IWorld world, Vector3 point, Vector3 toWall, float maxDepth, out Vector3 onWall)
        {
            for (float depth = 0f; depth <= maxDepth; depth += DEPTH_STEP)
            {
                onWall = point + toWall * depth;

                if (HasWallBehind(world, onWall, toWall))
                    return true;
            }

            onWall = point;

            return false;
        }

        /// <summary>Ближайшая опора для кисти: сама цель, верхний край блока под ней или место ближе к телу.</summary>
        /// <param name="towardBody">Горизонтальное направление вдоль стены к середине тела.</param>
        /// <param name="maxDrop">Как далеко кисть может соскользнуть вниз, в метрах.</param>
        /// <param name="maxSlide">Как далеко кисть может сдвинуться к телу, в метрах.</param>
        public static bool TryFindHandHold(
            IWorld world,
            Vector3 target,
            Vector3 toWall,
            Vector3 towardBody,
            float maxDrop,
            float maxSlide,
            out Vector3 hold
        )
        {
            hold = target;

            if (HasWallBehind(world, target, toWall))
                return true;

            for (float drop = SEARCH_STEP; drop <= maxDrop; drop += SEARCH_STEP)
            {
                Vector3 lower = target + Vector3.down * drop;

                if (HasWallBehind(world, lower, toWall) == false)
                    continue;

                float edgeTop = Mathf.Floor(lower.y + 1f);
                hold = new Vector3(lower.x, Mathf.Min(edgeTop, target.y), lower.z);

                return true;
            }

            for (float slide = SEARCH_STEP; slide <= maxSlide; slide += SEARCH_STEP)
            {
                Vector3 closer = target + towardBody * slide;

                if (HasWallBehind(world, closer, toWall) == false)
                    continue;

                hold = closer;

                return true;
            }

            return false;
        }
    }
}
