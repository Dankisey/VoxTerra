using Unity.Mathematics;

namespace _Project.Code.Shared.World
{
    /// <summary>
    /// Всё, что симуляция знает о воксельном мире.
    /// </summary>
    /// <remarks>
    /// Интерфейс узкий сознательно: ни про слоты, ни про палитру, ни про задания генерации
    /// ни одна система знать не должна. Именно ради этой границы конвейер чанков вынесен
    /// из ECS на кадровый проход, а не оформлен фичей.
    ///
    /// Запрос блока тотален и никогда не отвечает «не знаю»: ниже мира и в нерезидентном
    /// чанке — камень, выше мира — воздух.
    /// </remarks>
    public interface IWorld
    {
        BlockType GetBlock(int3 worldPosition);

        bool IsSolid(int3 worldPosition);

        bool IsResident(int3 chunkCoordinate);
    }
}
