using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Свободный воздушный отрезок для всей коробки существа, без требования опоры.</summary>
    /// <remarks>Чистая проверка для задания Burst; неизвестные блоки закрыты обычным читателем мира.</remarks>
    public static class FlightPath
    {
        private const float LINE_CHECK_STEP = 0.1f;

        public static bool TryFindEnd<TBlocks>(in TBlocks blocks, PathAgent agent, float3 from, float3 to, int checkLimit, out float3 end)
            where TBlocks : IBlockReader
        {
            float length = math.distance(from, to);
            int checks = math.max(1, (int)math.ceil(length / LINE_CHECK_STEP));
            int allowedChecks = math.min(checks, math.max(1, checkLimit));
            float3 previous = from;
            end = from;

            for (int check = 1; check <= allowedChecks; check++)
            {
                float3 feet = check == checks ? to : math.lerp(from, to, (float)check / checks);

                if (VoxelBox.IsBlockedBetween(blocks, previous, feet, agent.Radius, agent.Height))
                    return false;

                previous = feet;
                end = feet;
            }

            return true;
        }
    }
}
