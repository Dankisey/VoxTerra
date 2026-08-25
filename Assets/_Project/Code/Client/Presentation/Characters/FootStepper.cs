using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Арифметика постановки стоп: поиск опоры, цель переноса, дуга и выдавливание из блоков.
    /// </summary>
    /// <remarks>
    /// Чистые функции без состояния и без Unity-объектов — состояние держит
    /// <see cref="FootPlacement"/>. Разделение не ради красоты: именно эти функции проверяются
    /// тестами без сцены, а на «нога встала в блок» глазами в редакторе можно смотреть
    /// неделю и не поймать.
    ///
    /// Тригонометрия и <c>sin</c> здесь допустимы: запрет на них касается генерации мира,
    /// где нужна побитовая идентичность между машинами. Шагатель ничего не решает в игре —
    /// он рисует.
    /// </remarks>
    public static class FootStepper
    {
        /// <summary>Сколько шагов делает выдавливание стопы из твёрдого блока.</summary>
        private const int PUSH_OUT_STEPS = 4;

        /// <summary>
        /// Ищет верхнюю грань ближайшей опоры под точкой.
        /// </summary>
        /// <remarks>
        /// Щуп идёт сверху вниз и останавливается на первом твёрдом блоке: так стопа встаёт
        /// на ступеньку, а не проваливается к её подножию. Не нашлось ничего в отведённом
        /// диапазоне — персонаж в воздухе, и стопам полагается другое поведение.
        /// </remarks>
        public static bool TryFindGround(IWorld world, float3 point, float probeUp, float probeDown, out float groundHeight)
        {
            int column = (int)math.floor(point.x);
            int depth = (int)math.floor(point.z);
            int top = (int)math.floor(point.y + probeUp);
            int bottom = (int)math.floor(point.y - probeDown);

            for (int y = top; y >= bottom; y--)
            {
                if (world.IsSolid(new int3(column, y, depth)) == false)
                    continue;

                groundHeight = y + 1;

                return true;
            }

            groundHeight = point.y;

            return false;
        }

        /// <summary>
        /// Точка, в которую стопа поедет: дом, сдвинутый вперёд по скорости и посаженный
        /// на найденную опору.
        /// </summary>
        /// <remarks>
        /// Сдвиг вперёд — это предсказание: пока нога летит, тело успевает уехать, и стопа,
        /// поставленная в текущий дом, окажется позади. При доле сдвига, равной единице,
        /// стопа приземляется ровно туда, где дом окажется к концу переноса, — именно поэтому
        /// после постановки её не приходится подтягивать, а подтягивание и есть проскальзывание.
        /// </remarks>
        public static float3 StepTargetOf(
            IWorld world,
            float3 home,
            float3 velocity,
            float ankleHeight,
            CharacterAnimationSettings settings)
        {
            float swingSeconds = SwingSecondsOf(settings);
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float3 target = home + horizontal * (swingSeconds * settings.StepLeadShare);

            if (TryFindGround(world, target, settings.GroundProbeUp, settings.GroundProbeDown, out float groundHeight))
                target.y = groundHeight + ankleHeight;
            else
                target.y = home.y;

            return PushedOutOfSolids(world, target, home);
        }

        /// <summary>Точка стопы в середине переноса: прямая от старой точки к новой плюс дуга.</summary>
        public static float3 SwingPositionOf(float3 from, float3 to, float phase, float arcHeight)
        {
            float clamped = math.saturate(phase);
            float3 position = math.lerp(from, to, clamped);

            position.y += math.sin(clamped * math.PI) * arcHeight;

            return position;
        }

        /// <summary>
        /// Выдавливает точку из твёрдого блока в сторону тела.
        /// </summary>
        /// <remarks>
        /// Габарит модели шире коробки столкновений по построению — кисти и стопы обязаны
        /// выходить за неё, иначе шаг не читается. Значит эффектор может оказаться в стене
        /// там, где само тело проходит. Подтягивание к телу решает это без исключений
        /// в симуляции: в проёме шириной в блок персонаж сам прижимает конечности.
        /// </remarks>
        public static float3 PushedOutOfSolids(IWorld world, float3 point, float3 towardsBody)
        {
            if (IsInsideSolid(world, point) == false)
                return point;

            for (int step = 1; step <= PUSH_OUT_STEPS; step++)
            {
                float3 pulled = math.lerp(point, towardsBody, step / (float)PUSH_OUT_STEPS);

                if (IsInsideSolid(world, pulled) == false)
                    return pulled;
            }

            return towardsBody;
        }

        /// <summary>Длительность переноса в секундах: тики плана, переведённые в кадровое время.</summary>
        public static float SwingSecondsOf(CharacterAnimationSettings settings)
        {
            return settings.SwingTicks * SimulationTime.TICK_DELTA;
        }

        private static bool IsInsideSolid(IWorld world, float3 point)
        {
            return world.IsSolid(new int3(
                (int)math.floor(point.x),
                (int)math.floor(point.y),
                (int)math.floor(point.z)));
        }
    }
}
